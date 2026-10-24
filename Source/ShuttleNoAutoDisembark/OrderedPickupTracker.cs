using System.Collections.Generic;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 追踪“玩家下达的有序命令（ordered job）”对应的目标物品。
/// 只做非常窄的记录：pawnId -> thingId（短时间有效），用于在实际开始手持时打标记。
/// </summary>
internal static class OrderedPickupTracker
{
    private static readonly Dictionary<int, string> PendingThingSigByPawnId = new Dictionary<int, string>();
    private static readonly Dictionary<int, int> PendingUntilTickByPawnId = new Dictionary<int, int>();
    private static readonly object LockObj = new object();

    public static void MarkOrdered(Pawn pawn, Thing thing, int ttlTicks = 2000)
    {
        if (pawn == null || thing == null)
            return;

        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;
        if (now < 0)
            return;

        var sig = ThingSignature.Build(thing);
        if (sig == null)
            return;

        lock (LockObj)
        {
            PendingThingSigByPawnId[pawn.thingIDNumber] = sig;
            PendingUntilTickByPawnId[pawn.thingIDNumber] = now + ttlTicks;
        }
    }

    public static bool IsPendingOrderedThing(Pawn pawn, Thing thing)
    {
        if (pawn == null || thing == null)
            return false;

        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;
        if (now < 0)
            return false;

        lock (LockObj)
        {
            if (!PendingThingSigByPawnId.TryGetValue(pawn.thingIDNumber, out var sig))
                return false;

            if (PendingUntilTickByPawnId.TryGetValue(pawn.thingIDNumber, out var until) && now > until)
            {
                PendingThingSigByPawnId.Remove(pawn.thingIDNumber);
                PendingUntilTickByPawnId.Remove(pawn.thingIDNumber);
                return false;
            }

            var have = ThingSignature.Build(thing);
            return sig == have;
        }
    }

    /// <summary>读取存档时调用。</summary>
    public static void ClearAll()
    {
        lock (LockObj)
        {
            PendingThingSigByPawnId.Clear();
            PendingUntilTickByPawnId.Clear();
        }
    }

}

