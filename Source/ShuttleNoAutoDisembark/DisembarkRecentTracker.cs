using System.Collections.Generic;
using Verse;

namespace ShuttleNoAutoDisembark;

internal static class DisembarkRecentTracker
{
    // key: pawn.thingIDNumber, value: untilTick
    private static readonly Dictionary<int, int> RecentUntil = new Dictionary<int, int>();
    private static readonly object LockObj = new object();

    public static void Mark(Pawn pawn, int ticks)
    {
        if (pawn == null)
            return;

        var tm = Find.TickManager;
        if (tm == null)
            return;

        lock (LockObj)
            RecentUntil[pawn.thingIDNumber] = tm.TicksGame + ticks;
    }

    public static bool IsRecent(Pawn pawn)
    {
        if (pawn == null)
            return false;

        var tm = Find.TickManager;
        if (tm == null)
            return false;

        var now = tm.TicksGame;
        lock (LockObj)
        {
            if (!RecentUntil.TryGetValue(pawn.thingIDNumber, out var until))
                return false;
            if (now > until)
            {
                RecentUntil.Remove(pawn.thingIDNumber);
                return false;
            }
            return true;
        }
    }

    public static void CleanupExpired()
    {
        var tm = Find.TickManager;
        if (tm == null)
            return;

        var now = tm.TicksGame;
        lock (LockObj)
        {
            if (RecentUntil.Count == 0)
                return;

            var toRemove = new List<int>();
            foreach (var kv in RecentUntil)
            {
                if (now > kv.Value)
                    toRemove.Add(kv.Key);
            }

            for (var i = 0; i < toRemove.Count; i++)
                RecentUntil.Remove(toRemove[i]);
        }
    }

    /// <summary>读取存档时调用。thingIDNumber 每个存档都会重新分配，跨存档保留会误伤别的 Pawn。</summary>
    public static void ClearAll()
    {
        lock (LockObj)
            RecentUntil.Clear();
    }

}

