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
    private static void GetDropPriority_Postfix(ShipJob_Unload __instance, Thing t, ref float __result)
    {
        if (__instance == null || t == null || !ManualUnloadBypass.IsManualItemsOnly(__instance))
            return;

        if (t is not Pawn)
            return;

        if (UnloadDropModeField?.GetValue(__instance) is not TransportShipDropMode.NonRequired)
            return;

        __result = -1e9f;
    }

    public static bool Drop_Prefix(ShipJob_Unload __instance)
    {
        if (__instance == null)
            return true;

        // 手动「只卸货」：原版 NonRequired 阶段结束后会把 dropMode 改为 PawnsOnly/All 继续卸人，这里直接结束任务。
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

        if (!ShuttleUnloadTarget.Matches(transportShip, out var vanillaPassenger))
            return true;

        var dm = UnloadDropModeField?.GetValue(__instance);
        if (dm == null)
            return true;

        var code = (int)dm;

        // 关闭「拦截」：不拦截 Drop，让原版卸货任务按阶段继续。
        if (!ShuttleNoAutoDisembarkMod.Settings.interceptLandingUnload)
        {
            return true;
        }

        var shouldBlock = ShuttleUnloadTarget.ShouldBlockDropMode(code, vanillaPassenger);
        if (!shouldBlock)
        {
            return true;
        }

        return false;
    }
}
