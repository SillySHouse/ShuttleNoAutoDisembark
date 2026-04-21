using System;
using System.Collections.Generic;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 记录“装载时 Pawn 手持物”，到达卸载时把该物品还给 Pawn（等效绑定）。
/// </summary>
internal static class CarriedCargoBinder
{
    // pawnId -> thingId（手持物）
    private static readonly Dictionary<int, int> _carriedThingIdByPawnId = new Dictionary<int, int>();

    // pawnId -> pending thing（卸载时先掉出来的物品，等待 Pawn 出舱后归还）
    private static readonly Dictionary<int, Thing> _pendingThingByPawnId = new Dictionary<int, Thing>();

    // thingId -> pawnId（反查）
    private static readonly Dictionary<int, int> _pawnIdByThingId = new Dictionary<int, int>();

    private static readonly object LockObj = new object();

    public static void RecordCarryOnLoad(Pawn pawn, Thing carried)
    {
        if (pawn == null || carried == null)
            return;

        lock (LockObj)
        {
            _carriedThingIdByPawnId[pawn.thingIDNumber] = carried.thingIDNumber;
            _pawnIdByThingId[carried.thingIDNumber] = pawn.thingIDNumber;
        }

        if (ShuttleNoAutoDisembarkMod.Settings.debugTraceDisembarkBehavior)
        {
            var tm = Find.TickManager;
            Log.Message($"[ShuttleNoAutoDisembark][BIND] record pawn={pawn} pawnId={pawn.thingIDNumber} tick={(tm == null ? -1 : tm.TicksGame)} carried={carried} thingId={carried.thingIDNumber}");
        }
    }

    public static void NotifyUnloadedThing(Thing thing)
    {
        if (thing == null)
            return;

        int pawnId;
        lock (LockObj)
        {
            if (!_pawnIdByThingId.TryGetValue(thing.thingIDNumber, out pawnId))
                return;
            _pendingThingByPawnId[pawnId] = thing;
        }

        if (ShuttleNoAutoDisembarkMod.Settings.debugTraceDisembarkBehavior)
        {
            var tm = Find.TickManager;
            Log.Message($"[ShuttleNoAutoDisembark][BIND] pending thing={thing} thingId={thing.thingIDNumber} -> pawnId={pawnId} tick={(tm == null ? -1 : tm.TicksGame)}");
        }
    }

    public static void NotifyUnloadedPawn(Pawn pawn)
    {
        if (pawn == null)
            return;

        Thing pending;
        lock (LockObj)
        {
            if (!_pendingThingByPawnId.TryGetValue(pawn.thingIDNumber, out pending))
                return;
            _pendingThingByPawnId.Remove(pawn.thingIDNumber);
        }

        if (ShuttleNoAutoDisembarkMod.Settings.debugTraceDisembarkBehavior)
        {
            var tm = Find.TickManager;
            Log.Message($"[ShuttleNoAutoDisembark][BIND] giveback pawn={pawn} pawnId={pawn.thingIDNumber} tick={(tm == null ? -1 : tm.TicksGame)} thing={pending}");
        }

        TryGiveBack(pawn, pending);
    }

    private static void TryGiveBack(Pawn pawn, Thing thing)
    {
        if (pawn == null || thing == null)
            return;

        try
        {
            // 先从地图容器移除，才能塞回 Pawn
            if (thing.Spawned)
                thing.DeSpawn();

            // 优先继续手持
            if (pawn.carryTracker != null && pawn.carryTracker.CarriedThing == null && pawn.carryTracker.TryStartCarry(thing))
                return;

            // 其次进背包
            var inv = pawn.inventory?.innerContainer;
            if (inv != null && inv.TryAddOrTransfer(thing, canMergeWithExistingStacks: true))
                return;

            // 兜底：放到脚下
            if (pawn.Spawned && pawn.Map != null)
                GenPlace.TryPlaceThing(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near);
        }
        catch (Exception e)
        {
            Log.Warning($"[ShuttleNoAutoDisembark] Give back carried cargo failed: {e}");
        }
    }
}

