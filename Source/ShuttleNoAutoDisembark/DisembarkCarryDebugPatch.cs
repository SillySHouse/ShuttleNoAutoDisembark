using System;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 调试：在“最近下机窗口”内打印携带物/丢弃相关信息，帮助定位谁在触发 drop。
/// </summary>
internal static class DisembarkCarryDebugPatch
{
    private static bool DebugOn => ShuttleNoAutoDisembarkMod.Settings is { enabled: true, debugDisembarkCarryLogs: true };

    public static void Apply(Harmony harmony)
    {
        var t = AccessTools.TypeByName("Verse.AI.Toils_Haul");
        if (t == null)
            return;

        // DropCarriedThing 会被多处调用；这里只做日志，不拦截行为
        var m = AccessTools.Method(t, "DropCarriedThing");
        if (m == null)
            return;

        harmony.Patch(m, postfix: new HarmonyMethod(typeof(DisembarkCarryDebugPatch), nameof(DropCarriedThing_Postfix)));
    }

    private static void DropCarriedThing_Postfix(ref Toil __result)
    {
        if (!DebugOn || __result == null)
            return;

        var toil = __result;
        var oldInit = __result.initAction;
        __result.initAction = () =>
        {
            oldInit?.Invoke();

            try
            {
                var actor = toil.actor;
                if (actor == null)
                    return;

                if (!DisembarkRecentTracker.IsRecent(actor))
                    return;

                var tm = Find.TickManager;
                var now = tm == null ? -1 : tm.TicksGame;
                var carried = actor.carryTracker?.CarriedThing;
                Log.Message($"[ShuttleNoAutoDisembark][DBG] Toils_Haul.DropCarriedThing pawn={actor} id={actor.thingIDNumber} tick={now} carried={(carried == null ? "null" : carried.ToString())}");
            }
            catch (Exception e)
            {
                Log.Warning($"[ShuttleNoAutoDisembark] debug drop trace failed: {e}");
            }
        };
    }
}

