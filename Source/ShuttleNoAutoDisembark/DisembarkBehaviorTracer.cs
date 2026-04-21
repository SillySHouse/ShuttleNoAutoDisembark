using System.Collections.Generic;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 调试：追踪 Pawn 的 job/位置变化（用于定位下机后为什么会去“放下物品”）。
/// </summary>
internal static class DisembarkBehaviorTracer
{
    private sealed class State
    {
        public string LastJob;
        public IntVec3 LastPos;
        public Pawn Pawn;
    }

    private static readonly Dictionary<int, State> States = new Dictionary<int, State>();
    private static int _nextTick;

    public static void Register(Pawn pawn)
    {
        if (pawn == null || !ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.debugTraceDisembarkBehavior)
            return;

        var job = pawn.CurJobDef == null ? "null" : pawn.CurJobDef.defName;
        var st = new State { LastJob = job, LastPos = pawn.Position, Pawn = pawn };
        States[pawn.thingIDNumber] = st;

        var tm = Find.TickManager;
        Log.Message($"[ShuttleNoAutoDisembark][TRACE] start pawn={pawn} id={pawn.thingIDNumber} tick={(tm == null ? -1 : tm.TicksGame)} pos={pawn.Position} job={job} carried={(pawn.carryTracker?.CarriedThing == null ? "null" : pawn.carryTracker.CarriedThing.ToString())}");
    }

    public static void Tick()
    {
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.debugTraceDisembarkBehavior)
            return;

        if (States.Count == 0)
            return;

        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;
        if (now >= 0)
        {
            if (now < _nextTick)
                return;
            _nextTick = now + 10; // 降频：避免调试追踪导致卡顿
        }

        var keys = new List<int>(States.Keys);
        for (var i = 0; i < keys.Count; i++)
        {
            var id = keys[i];
            if (!States.TryGetValue(id, out var st) || st == null)
            {
                States.Remove(id);
                continue;
            }

            var pawn = st.Pawn;
            if (pawn == null || pawn.Dead)
            {
                States.Remove(id);
                continue;
            }

            var job = pawn.CurJobDef == null ? "null" : pawn.CurJobDef.defName;
            if (job != st.LastJob)
            {
                Log.Message($"[ShuttleNoAutoDisembark][TRACE] job pawn={pawn} id={id} tick={now} {st.LastJob} -> {job}({pawn.CurJob?.targetA.Cell ?? IntVec3.Invalid})");
                st.LastJob = job;
            }

            if (pawn.Position != st.LastPos)
            {
                Log.Message($"[ShuttleNoAutoDisembark][TRACE] move pawn={pawn} id={id} tick={now} {st.LastPos} -> {pawn.Position}");
                st.LastPos = pawn.Position;
            }
        }
    }
}

