using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 小人刚下机时，阻止自动获得 UnloadYourInventory 任务（该任务会把手持物找地方放下）。
/// </summary>
internal static class BlockUnloadYourInventoryJobPatch
{
    public static void Apply(Harmony harmony)
    {
        var giverType = AccessTools.TypeByName("RimWorld.JobGiver_UnloadYourInventory");
        var tryGive = AccessTools.Method(giverType, "TryGiveJob", new[] { typeof(Pawn) });
        if (tryGive == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] JobGiver_UnloadYourInventory.TryGiveJob not found; cannot block unload-your-inventory job.");
            return;
        }

        harmony.Patch(
            tryGive,
            prefix: new HarmonyMethod(typeof(BlockUnloadYourInventoryJobPatch), nameof(TryGiveJob_Prefix)));
    }

    private static bool TryGiveJob_Prefix(Pawn pawn, ref Job __result)
    {
        if (pawn == null ||
            !ShuttleNoAutoDisembarkMod.Settings.enabled ||
            !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return true;

        if (!DisembarkRecentTracker.IsRecent(pawn))
            return true;

        if (ShuttleNoAutoDisembarkMod.Settings.debugDisembarkCarryLogs)
        {
            var tm = Find.TickManager;
            Log.Message($"[ShuttleNoAutoDisembark][DBG] Block UnloadYourInventory pawn={pawn} id={pawn.thingIDNumber} tick={(tm == null ? -1 : tm.TicksGame)} carried={(pawn.carryTracker?.CarriedThing == null ? "null" : pawn.carryTracker.CarriedThing.ToString())}");
        }

        __result = null;
        return false;
    }
}

