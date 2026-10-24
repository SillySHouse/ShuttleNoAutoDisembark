using System.Collections.Generic;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 当玩家在 FloatMenu 里点击“拾取/拿起”相关选项后，为该 pawn 开一个短窗口：
/// 下一个成功开始手持的 Thing 一律视为“手动拾取”，用于跨地图绑定。
/// </summary>
internal static class ManualPickupNextCarryTracker
{
    private static readonly Dictionary<int, int> UntilTickByPawnId = new Dictionary<int, int>();
    private static readonly object LockObj = new object();

    public static void Arm(Pawn pawn, int ttlTicks = 2000)
    {
        if (pawn == null)
            return;

        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;
        if (now < 0)
            return;

        lock (LockObj)
            UntilTickByPawnId[pawn.thingIDNumber] = now + ttlTicks;
    }

    public static bool IsArmed(Pawn pawn)
    {
        if (pawn == null)
            return false;

        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;
        if (now < 0)
            return false;

        lock (LockObj)
        {
            if (!UntilTickByPawnId.TryGetValue(pawn.thingIDNumber, out var until))
                return false;
            if (now > until)
            {
                UntilTickByPawnId.Remove(pawn.thingIDNumber);
                return false;
            }
            return true;
        }
    }

    public static void Consume(Pawn pawn)
    {
        if (pawn == null) return;
        lock (LockObj)
            UntilTickByPawnId.Remove(pawn.thingIDNumber);
    }

    /// <summary>读取存档时调用。</summary>
    public static void ClearAll()
    {
        lock (LockObj)
            UntilTickByPawnId.Clear();
    }

}

