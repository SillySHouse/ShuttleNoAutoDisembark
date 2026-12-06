using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 客运穿梭机着陆后的 <see cref="ShipJob_Unload.Drop"/> 拦截；总开关见 Mod 设置。
/// 手动「只卸货」时压低 <see cref="ShipJob_Unload.GetDropPriority"/> 中小人的优先级，并在只剩小人时直接结束任务，避免与货物一起被卸下。
/// </summary>
internal static class PassengerShuttleUnloadPatch
{
    // 自动卸载（允许 Drop）在落地后的前 1 秒延迟触发
    private const int AutoUnloadDelayTicks = 60; // 1s ~= 60 tick
    private static readonly Dictionary<int, int> AutoUnloadDelayUntilTickByShipId = new Dictionary<int, int>();
    private static readonly object DelayLockObj = new object();

    // 避免每次 Drop/ TickInterval 都做昂贵的船体匹配：按 shipThingId 缓存一次。
    private static readonly Dictionary<int, bool> IsTargetPassengerShuttleByShipThingId = new Dictionary<int, bool>();
    private static readonly object TargetCacheLockObj = new object();

    private static readonly FieldInfo UnloadDropModeField = AccessTools.Field(typeof(ShipJob_Unload), "dropMode");
    private static readonly FieldInfo ShipJobTransportShipField = AccessTools.Field(typeof(ShipJob), "transportShip");

    public static void Apply(Harmony harmony)
    {
        var unloadType = AccessTools.TypeByName("RimWorld.ShipJob_Unload");
        if (unloadType == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] RimWorld.ShipJob_Unload not found.");
            return;
        }

        var drop = AccessTools.Method(unloadType, "Drop");
        if (drop == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] ShipJob_Unload.Drop not found.");
            return;
        }

        harmony.Patch(drop, prefix: new HarmonyMethod(typeof(PassengerShuttleUnloadPatch), nameof(Drop_Prefix)));

        var tryStart = AccessTools.Method(unloadType, nameof(ShipJob_Unload.TryStart), System.Type.EmptyTypes);
        if (tryStart != null)
            harmony.Patch(tryStart, postfix: new HarmonyMethod(typeof(PassengerShuttleUnloadPatch), nameof(TryStart_Postfix)));

        var getPri = AccessTools.Method(typeof(ShipJob_Unload), "GetDropPriority", new[] { typeof(Thing) });
        if (getPri == null)
            Log.Warning("[ShuttleNoAutoDisembark] ShipJob_Unload.GetDropPriority not found; manual item unload may still eject pawns.");
        else
            harmony.Patch(getPri, postfix: new HarmonyMethod(typeof(PassengerShuttleUnloadPatch), nameof(GetDropPriority_Postfix)));
    }

    /// <summary>
    /// 运输舱内是否还有「东西」且全部为 <see cref="Pawn"/>（无其它实体货物）。
    /// </summary>
    private static bool OnlyPawnsRemainInTransporter(ShipJob_Unload job)
    {
        if (job == null || ShipJobTransportShipField == null)
            return false;

        var ship = ShipJobTransportShipField.GetValue(job) as TransportShip;
        var inner = ship?.TransporterComp?.innerContainer;
        if (inner is not { Count: > 0 })
            return false;

        foreach (var t in inner)
        {
            if (t is not Pawn)
                return false;
        }

        return true;
    }

    // 参数名须与原版 GetDropPriority(Thing t) 一致，否则 Harmony 无法绑定。
    //
    // 原版 Drop() 每次只卸优先级最高、且大于 0 的一件（小人 1、动物 0.5、物品 0.25），没有大于 0 的就结束任务；
    // 卸载过程中不会改 dropMode。所以：
    //   只卸货：小人压成负数，永远轮不到。
    //   先货后人：小人压到物品之下但仍大于 0，物品卸完后接着卸小人。
    private static void GetDropPriority_Postfix(ShipJob_Unload __instance, Thing t, ref float __result)
    {
        if (__instance == null || t is not Pawn || __result <= 0f)
            return;

        switch (ManualUnloadBypass.KindOf(__instance))
        {
            case ManualUnloadKind.Items:
                __result = -1e9f;
                break;
            case ManualUnloadKind.ItemsThenPawns:
                __result *= 0.1f; // 小人 0.1、动物 0.05，都低于物品的 0.25
                break;
        }
    }

    internal static bool ShouldDelayAutoUnload(int shipThingId)
    {
        var tm = Find.TickManager;
        if (tm == null)
            return false;

        var now = tm.TicksGame;
        lock (DelayLockObj)
        {
            if (!AutoUnloadDelayUntilTickByShipId.TryGetValue(shipThingId, out var until))
                return false;

            if (now < until)
                return true;

            return false;
        }
    }

    public static bool Drop_Prefix(ShipJob_Unload __instance)
    {
        if (__instance == null)
            return true;

        // 手动「只卸货」：只剩小人时直接结束任务（小人的优先级已被压成负数，这里是双保险）。
        if (ManualUnloadBypass.IsManualItemsOnly(__instance) && UnloadDropModeField != null)
        {
            var itemDropMode = UnloadDropModeField.GetValue(__instance);
            if (itemDropMode is TransportShipDropMode idm)
            {
                if (idm == TransportShipDropMode.None)
                    return false;
                if (idm == TransportShipDropMode.NonRequired && OnlyPawnsRemainInTransporter(__instance))
                {
                    UnloadDropModeField.SetValue(__instance, TransportShipDropMode.None);
                    return false;
                }

                if (idm != TransportShipDropMode.NonRequired)
                {
                    UnloadDropModeField.SetValue(__instance, TransportShipDropMode.None);
                    return false;
                }

            }
        }

        // 手动按钮入队的卸货：同一 ShipJob 会多次调用 Drop，须全程放行。
        if (ManualUnloadBypass.IsManualJob(__instance))
            return true;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled)
            return true;

        // 热路径：Drop 会被频繁调用，避免每次 TypeByName/Field 反射查找。
        var transportShip = ShipJobTransportShipField?.GetValue(__instance) as TransportShip;
        if (transportShip == null)
            return true;

        var shipThing = transportShip.shipThing;
        if (shipThing == null)
            return true;

        // 仅玩家殖民地的穿梭机；任务/帝国等其它派系船体不拦截，避免任务不下客。
        if (shipThing.Faction != Faction.OfPlayer)
            return true;

        var shipThingId = shipThing.thingIDNumber;
        bool isTarget;
        lock (TargetCacheLockObj)
        {
            if (!IsTargetPassengerShuttleByShipThingId.TryGetValue(shipThingId, out isTarget))
            {
                isTarget = ShuttleUnloadTarget.Matches(transportShip, out _);
                IsTargetPassengerShuttleByShipThingId[shipThingId] = isTarget;
            }
        }
        if (!isTarget)
            return true;

        var dm = UnloadDropModeField?.GetValue(__instance);
        if (dm == null)
            return true;

        var code = (int)dm;

        var shouldBlock = ShuttleUnloadTarget.ShouldBlockDropMode(code, false);
        if (!shouldBlock)
            return true;

        // 原版着陆卸载一律拦截。开了自动卸货／卸人时，
        // 由 ManualUnloadSpeedPatch 在延迟结束后把它换成对应的手动卸载任务（全开时先卸货再卸人）。
        return false;
    }

    // 每次新的 ShipJob_Unload 开始时，重新写入一次延迟窗口；
    // 否则“字典里 until 已经过期”会导致后续落地瞬间卸载。
    private static void TryStart_Postfix(ShipJob_Unload __instance, bool __result)
    {
        if (__instance == null || !__result)
            return;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled)
            return;

        if (ManualUnloadBypass.IsManualJob(__instance))
            return;

        var transportShip = ShipJobTransportShipField?.GetValue(__instance) as TransportShip;
        if (transportShip == null)
            return;

        // 当前地图人和货都不自动卸：不延迟
        if (!LandingUnloadPolicy.AllowsAny(transportShip))
            return;

        var shipThing = transportShip.shipThing;
        if (shipThing == null)
            return;

        if (shipThing.Faction != Faction.OfPlayer)
            return;

        if (!ShuttleUnloadTarget.Matches(transportShip, out var vanillaPassenger))
            return;

        var dm = UnloadDropModeField?.GetValue(__instance);
        if (dm == null)
            return;

        var code = (int)dm;
        var shouldBlock = ShuttleUnloadTarget.ShouldBlockDropMode(code, vanillaPassenger);
        if (!shouldBlock)
            return;

        var tm = Find.TickManager;
        if (tm == null)
            return;

        var shipThingId = shipThing.thingIDNumber;
        lock (DelayLockObj)
            AutoUnloadDelayUntilTickByShipId[shipThingId] = tm.TicksGame + AutoUnloadDelayTicks;
    }


    /// <summary>读取存档时调用。shipThingId 每个存档都会重新分配，缓存不能跨存档保留。</summary>
    public static void ClearAll()
    {
        lock (DelayLockObj)
            AutoUnloadDelayUntilTickByShipId.Clear();
        lock (TargetCacheLockObj)
            IsTargetPassengerShuttleByShipThingId.Clear();
    }

}
