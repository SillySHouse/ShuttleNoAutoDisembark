using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 原版 <see cref="ShipJob_Unload.TickInterval"/> 约每 60 tick 才 <c>Drop()</c> 一次；对手动卸货及「全卸」下玩家客运着陆任务连发 <c>Drop()</c>。
/// 客运舱货可能在多个 <see cref="CompTransporter"/>（<see cref="CompShuttle.cachedTransporterList"/>）里；着陆任务结束后若仍有非小人货物，追加 <c>All</c> 卸货。
/// </summary>
internal static class ManualUnloadSpeedPatch
{
    private const int MaxExtraDropsPerTick = 4096;

    private static readonly FieldInfo TransportShipField = AccessTools.Field(typeof(ShipJob), "transportShip");
    private static readonly FieldInfo ShipJobsField = AccessTools.Field(typeof(TransportShip), "shipJobs");
    private static readonly FieldInfo CurJobField = AccessTools.Field(typeof(TransportShip), "curJob");
    private static readonly FieldInfo TransportShipOnJobField = AccessTools.Field(typeof(ShipJob), "transportShip");
    private static readonly FieldInfo UnloadDropModeField = AccessTools.Field(typeof(ShipJob_Unload), "dropMode");
    private static readonly FieldInfo UnloadUnforbidField = AccessTools.Field(typeof(ShipJob_Unload), "unforbidAll");
    private static readonly FieldInfo ShuttleCachedTransporterListField =
        AccessTools.Field(typeof(CompShuttle), "cachedTransporterList");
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
                if ((bool)ShouldEndGetter.Invoke(job, null))
                    break;
                DropMethod.Invoke(job, null);
            }
        }
        catch (Exception e)
        {
            Log.Warning($"[ShuttleNoAutoDisembark] Immediate unload failed: {e}");
        }
    }

    private static void TickInterval_Postfix(ShipJob_Unload __instance)
    {
        if (__instance == null || !ShouldBulkDrainThisUnloadJob(__instance))
            return;

        var ship = TransportShipField?.GetValue(__instance) as TransportShip;
        if (ship == null || !ship.ShipExistsAndIsSpawned)
            return;

        for (var i = 0; i < MaxExtraDropsPerTick; i++)
        {
            var ended = (bool)ShouldEndGetter.Invoke(__instance, null);
            if (ended)
                break;
            DropMethod.Invoke(__instance, null);
        }

        if (ManualUnloadBypass.IsManualJob(__instance))
            return;

        TryFollowUpCargoUnloadIfNeeded(ship, __instance);
    }

    /// <summary>
    /// 着陆自动任务结束后（或只剩货却卡在未结束）仍有多舱非小人货物时，追加 <c>All</c> 卸货。
    /// </summary>
    private static void TryFollowUpCargoUnloadIfNeeded(TransportShip ship, ShipJob_Unload job)
    {
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || ShuttleNoAutoDisembarkMod.Settings.interceptLandingUnload)
            return;

        if (ship.Disposed || job == null || ShouldEndGetter == null || CurJobField == null || UnloadDropModeField == null)
            return;

        if (!ReferenceEquals(CurJobField.GetValue(ship), job))
            return;

        if (!HasNonPawnCargoAnyTransporter(ship))
            return;

        // 已在卸 All 的本任务由连发 Drop 继续处理，勿再叠任务
        if (UnloadDropModeField.GetValue(job) is TransportShipDropMode.All)
            return;

        var ended = (bool)ShouldEndGetter.Invoke(job, null);
        var noPawnsLeft = NoPawnsInAnyTransporter(ship);

        if (!ended && !noPawnsLeft)
            return;

        try
        {
            PruneQueuedUnloadJobsExceptCurrent(ship);

            var newJob = ShipJobMaker.MakeShipJob(ShipJobDefOf.Unload) as ShipJob_Unload;
            if (newJob == null)
                return;

            TransportShipOnJobField?.SetValue(newJob, ship);
            UnloadDropModeField.SetValue(newJob, TransportShipDropMode.All);
            if (UnloadUnforbidField != null)
                UnloadUnforbidField.SetValue(newJob, true);

            ship.ForceJob(newJob);
        }
        catch (Exception e)
        {
            Log.Warning($"[ShuttleNoAutoDisembark] Follow-up cargo unload failed: {e}");
        }
    }

    private static IEnumerable<ThingOwner> EnumerateTransporterInners(TransportShip ship)
    {
        var seen = new HashSet<ThingOwner>();

        if (ship?.shipThing is ThingWithComps tw)
        {
            var shuttle = tw.TryGetComp<CompShuttle>();
            if (shuttle != null && ShuttleCachedTransporterListField != null)
            {
                var list = ShuttleCachedTransporterListField.GetValue(shuttle) as IList;
                if (list != null)
                {
                    foreach (var o in list)
                    {
                        if (o is not CompTransporter ct)
                            continue;
                        var inner = ct.innerContainer;
                        if (inner == null || !seen.Add(inner))
                            continue;
                        yield return inner;
                    }
                }
            }
        }

        var primary = ship?.TransporterComp?.innerContainer;
        if (primary != null && seen.Add(primary))
            yield return primary;
    }

    private static bool HasNonPawnCargoAnyTransporter(TransportShip ship)
    {
        foreach (var inner in EnumerateTransporterInners(ship))
        {
            foreach (var t in inner)
            {
                if (t is not Pawn)
                    return true;
            }
        }

        return false;
    }

    private static bool NoPawnsInAnyTransporter(TransportShip ship)
    {
        foreach (var inner in EnumerateTransporterInners(ship))
        {
            foreach (var t in inner)
            {
                if (t is Pawn)
                    return false;
            }
        }

        return true;
    }

    private static void PruneQueuedUnloadJobsExceptCurrent(TransportShip ship)
    {
        if (ship == null || ShipJobsField == null || CurJobField == null)
            return;

        var list = ShipJobsField.GetValue(ship) as IList;
        var cur = CurJobField.GetValue(ship) as ShipJob;
        if (list == null)
            return;

        var toRemove = new List<ShipJob>();
        foreach (var entry in list)
        {
            if (entry is ShipJob_Unload && !ReferenceEquals(entry, cur))
                toRemove.Add((ShipJob)entry);
        }

        foreach (var j in toRemove)
            ship.RemoveJob(j);
    }

    private static bool ShouldBulkDrainThisUnloadJob(ShipJob_Unload job)
    {
        if (job == null)
            return false;

        if (ManualUnloadBypass.IsManualJob(job))
            return true;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || ShuttleNoAutoDisembarkMod.Settings.interceptLandingUnload)
            return false;

        var ship = TransportShipField?.GetValue(job) as TransportShip;
        if (ship?.shipThing == null || ship.shipThing.Faction != Faction.OfPlayer)
            return false;

        return ShuttleUnloadTarget.Matches(ship, out _);
    }
}
