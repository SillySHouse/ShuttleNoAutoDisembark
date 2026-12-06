using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 原版 <see cref="ShipJob_Unload.TickInterval"/> 约每 60 tick 才 <c>Drop()</c> 一次；对手动卸载任务连发 <c>Drop()</c>，一次卸完。
/// 着陆自动卸载也在这里处理：原版着陆任务被拦住，延迟结束后按所在地图的开关换成对应的手动卸载任务。
/// </summary>
internal static class ManualUnloadSpeedPatch
{
    private const int MaxExtraDropsPerTick = 4096;

    private static readonly FieldInfo TransportShipField = AccessTools.Field(typeof(ShipJob), "transportShip");
    private static readonly FieldInfo CurJobField = AccessTools.Field(typeof(TransportShip), "curJob");
    private static readonly FieldInfo UnloadDropModeField = AccessTools.Field(typeof(ShipJob_Unload), "dropMode");
    private static readonly MethodInfo DropMethod = AccessTools.Method(typeof(ShipJob_Unload), "Drop");
    private static readonly MethodInfo ShouldEndGetter = AccessTools.Method(typeof(ShipJob_Unload), "get_ShouldEnd");

    public static void Apply(Harmony harmony)
    {
        var tick = AccessTools.Method(typeof(ShipJob_Unload), nameof(ShipJob_Unload.TickInterval));
        if (tick == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] ShipJob_Unload.TickInterval not found.");
            return;
        }

        if (DropMethod == null || ShouldEndGetter == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] ShipJob_Unload Drop/ShouldEnd not found; bulk unload disabled.");
            return;
        }

        harmony.Patch(tick, postfix: new HarmonyMethod(typeof(ManualUnloadSpeedPatch), nameof(TickInterval_Postfix)));

        // 任务启动的当场就排空，不等下一次 TickInterval。
        var tryStart = AccessTools.Method(typeof(ShipJob_Unload), nameof(ShipJob_Unload.TryStart));
        if (tryStart != null)
            harmony.Patch(tryStart, postfix: new HarmonyMethod(typeof(ManualUnloadSpeedPatch), nameof(TryStart_Postfix)));
        else
            Log.Warning("[ShuttleNoAutoDisembark] ShipJob_Unload.TryStart not found; immediate unload disabled.");
    }

    private static void TryStart_Postfix(ShipJob_Unload __instance, bool __result)
    {
        if (!__result || !ShouldBulkDrainThisUnloadJob(__instance))
            return;

        DrainNow(__instance);
    }

    /// <summary>
    /// 立即把这个卸载任务排空，不等飞船下一次 tick。
    /// 游戏暂停时 tick 不会来，没有这一步就得等玩家解除暂停才掉东西。
    /// 飞船尚未 spawn（着陆过程中）时不动，交给原来的 TickInterval 路径处理。
    /// </summary>
    public static void DrainNow(ShipJob_Unload job)
    {
        if (job == null || DropMethod == null || ShouldEndGetter == null)
            return;

        var ship = TransportShipField?.GetValue(job) as TransportShip;
        if (ship == null || ship.Disposed || !ship.ShipExistsAndIsSpawned)
            return;

        try
        {
            for (var i = 0; i < MaxExtraDropsPerTick; i++)
            {
                if (Finished(job))
                    break;
                DropMethod.Invoke(job, null);
            }
        }
        catch (Exception e)
        {
            Log.Warning($"[ShuttleNoAutoDisembark] Immediate unload failed: {e}");
        }
    }

    // 原版 Drop() 卸完后调用 End()，它只把 jobState 设为 Ended，不改 dropMode，所以 ShouldEnd 不够用。
    private static bool Finished(ShipJob_Unload job) =>
        job.jobState == ShipJobState.Ended || (bool)ShouldEndGetter.Invoke(job, null);

    // 已按开关做过决定的原版着陆卸载任务。每个着陆任务只在落地延迟结束时决定一次：
    // 之后再改开关不会让停着的穿梭机卸载，新开关等下一次着陆才生效。读档时清空。
    private static readonly HashSet<ShipJob_Unload> DecidedAutoJobs = new HashSet<ShipJob_Unload>();

    public static void ClearAll() => DecidedAutoJobs.Clear();

    /// <summary>
    /// 原版着陆卸载任务一律被 <see cref="PassengerShuttleUnloadPatch.Drop_Prefix"/> 拦着不动；
    /// 等落地延迟结束后，按穿梭机所在地图（殖民地内／外）的开关在这里换成对应的手动卸载：
    /// 只卸货＝「卸载所有货物」，只卸人＝「卸载所有乘客」，两项都开＝先卸完货再卸人。两项都关则一直拦着。
    /// 开关按当前地图判断，且每次着陆只判断一次，所以着陆后再改开关不会触发卸载。
    /// </summary>
    /// <returns>本次 tick 已由这里处理，调用方不必再做别的事。</returns>
    private static bool TryConvertAutoUnload(ShipJob_Unload job)
    {
        if (job == null || ManualUnloadBypass.IsManualJob(job) || !ShuttleNoAutoDisembarkMod.Settings.enabled)
            return false;

        var ship = TransportShipField?.GetValue(job) as TransportShip;
        if (ship == null || ship.Disposed || !ship.ShipExistsAndIsSpawned)
            return false;

        var shipThing = ship.shipThing;
        if (shipThing == null || shipThing.Faction != Faction.OfPlayer)
            return false;

        if (!ReferenceEquals(CurJobField?.GetValue(ship), job))
            return false;

        if (!ShuttleUnloadTarget.Matches(ship, out _))
            return false;

        if (UnloadDropModeField?.GetValue(job) is not TransportShipDropMode dm ||
            !ShuttleUnloadTarget.ShouldBlockDropMode((int)dm, false))
            return false;

        if (PassengerShuttleUnloadPatch.ShouldDelayAutoUnload(shipThing.thingIDNumber))
            return true;

        if (!DecidedAutoJobs.Add(job))
            return false;

        LandingUnloadPolicy.Get(ship, out var pawns, out var cargo);
        if (!pawns && !cargo)
            return false; // 全关：继续拦着，直到下次起飞

        if (cargo && pawns)
            ShuttleManualUnloadGizmoPatch.TryForceManualUnload(ship, TransportShipDropMode.All, ManualUnloadKind.ItemsThenPawns);
        else if (cargo)
            ShuttleManualUnloadGizmoPatch.TryForceManualUnload(ship, TransportShipDropMode.NonRequired, ManualUnloadKind.Items);
        else
            ShuttleManualUnloadGizmoPatch.TryForceManualUnload(ship, TransportShipDropMode.PawnsOnly, ManualUnloadKind.Pawns);
        return true;
    }

    private static void TickInterval_Postfix(ShipJob_Unload __instance)
    {
        if (TryConvertAutoUnload(__instance))
            return;

        if (__instance == null || !ShouldBulkDrainThisUnloadJob(__instance))
            return;

        var ship = TransportShipField?.GetValue(__instance) as TransportShip;
        if (ship == null || !ship.ShipExistsAndIsSpawned)
            return;

        for (var i = 0; i < MaxExtraDropsPerTick; i++)
        {
            if (Finished(__instance))
                break;
            DropMethod.Invoke(__instance, null);
        }
    }

    /// <summary>只对手动卸载任务（含由着陆自动卸载换成的）连发 Drop；原版着陆任务一律被拦着，连发没有意义。</summary>
    private static bool ShouldBulkDrainThisUnloadJob(ShipJob_Unload job) =>
        job != null && ManualUnloadBypass.IsManualJob(job);
}
