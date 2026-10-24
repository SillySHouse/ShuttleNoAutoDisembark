using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 仅记录“玩家手动下达拾取指令”导致的手持物：
/// - 只绑定 pawn 通过 playerForced 的 Job 成功拿到手上的 Thing。
/// - 跨地图到达落地时，只对这些被标记的 Thing 做回挂，避免误伤其它正常货物/背包内容。
/// </summary>
internal static class ManualPickupBinder
{
    // thingId -> pawnId
    private static readonly Dictionary<int, int> PawnIdByThingId = new Dictionary<int, int>();

    // signature -> pawnId (>=0 unique, -1 ambiguous)
    private static readonly Dictionary<string, int> PawnIdByThingSignature = new Dictionary<string, int>();

    private static readonly object LockObj = new object();

    public static void RecordIfManualPickup(Pawn pawn, Thing thing)
    {
        if (pawn == null || thing == null)
            return;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        // FloatMenu 入口：玩家点击“拾取/拿起”后，下一个成功手持的东西直接算手动拾取
        if (ManualPickupNextCarryTracker.IsArmed(pawn))
        {
            ManualPickupNextCarryTracker.Consume(pawn);
            Record(pawn, thing);
            return;
        }

        // 目标：尽量只抓“玩家手动拾取”的物品。
        // 现实：部分模组的拾取不会走 ordered-job / playerForced；这里用“拾取/入包类 Job + 目标就是该物品”兜底。
        var matched = OrderedPickupTracker.IsPendingOrderedThing(pawn, thing);
        if (!matched)
        {
            var job = pawn.jobs?.curJob;
            if (job?.def != null)
            {
                var tA = job.targetA.Thing;
                var tB = job.targetB.Thing;
                var targetsThisThing = tA == thing || tB == thing;
                if (targetsThisThing)
                {
                    if (job.playerForced)
                        matched = true;
                    else if (job.def == JobDefOf.TakeInventory)
                        matched = true;
                    else
                    {
                        var dn = job.def.defName ?? string.Empty;
                        if (dn.IndexOf("PickUp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            dn.IndexOf("Pickup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            dn.IndexOf("HaulToInventory", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            dn.IndexOf("TakeInventory", StringComparison.OrdinalIgnoreCase) >= 0)
                            matched = true;
                    }
                }
            }
        }

        if (!matched)
            return;

        Record(pawn, thing);
    }

    private static void Record(Pawn pawn, Thing thing)
    {
        lock (LockObj)
        {
            PawnIdByThingId[thing.thingIDNumber] = pawn.thingIDNumber;

            var sig = ThingSignature.Build(thing);
            if (sig != null)
            {
                if (!PawnIdByThingSignature.TryGetValue(sig, out var existing))
                    PawnIdByThingSignature[sig] = pawn.thingIDNumber;
                else if (existing != pawn.thingIDNumber)
                    PawnIdByThingSignature[sig] = -1;
            }
        }
    }

    /// <summary>用于卸包/FirstUnloadableThing：该物是否被本 Mod 记为「该 pawn 的手动拾取绑定」。</summary>
    public static bool IsPersonalManualPickupBoundTo(Pawn pawn, Thing thing)
    {
        if (pawn == null || thing == null)
            return false;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return false;

        var sig = ThingSignature.Build(thing);
        lock (LockObj)
        {
            if (PawnIdByThingId.TryGetValue(thing.thingIDNumber, out var byId) && byId == pawn.thingIDNumber)
                return true;
            if (sig != null && PawnIdByThingSignature.TryGetValue(sig, out var bySig) && bySig == pawn.thingIDNumber)
                return true;
        }

        return false;
    }

    public static bool TryGetBoundPawnId(int thingId, out int pawnId)
    {
        lock (LockObj)
            return PawnIdByThingId.TryGetValue(thingId, out pawnId);
    }

    public static bool TryGetBoundPawnIdBySignature(Thing thing, out int pawnId)
    {
        pawnId = 0;
        if (thing == null)
            return false;

        var sig = ThingSignature.Build(thing);
        if (sig == null)
            return false;

        lock (LockObj)
        {
            if (!PawnIdByThingSignature.TryGetValue(sig, out var pid))
                return false;
            if (pid <= 0)
                return false;
            pawnId = pid;
            return true;
        }
    }

    /// <summary>读取存档时调用。</summary>
    public static void ClearAll()
    {
        lock (LockObj)
        {
            PawnIdByThingId.Clear();
            PawnIdByThingSignature.Clear();
        }
    }

}

