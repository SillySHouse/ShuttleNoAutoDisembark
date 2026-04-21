using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 跨地图装载时：把 Pawn 手持物转入背包，避免变成穿梭机货物并在到达后被自动卸下。
/// </summary>
internal static class KeepCarriedItemsWhenLoadingPatch
{
    public static void Apply(Harmony harmony)
    {
        var m = AccessTools.Method(typeof(CompTransporter), nameof(CompTransporter.AddToTheToLoadList),
            new[] { typeof(TransferableOneWay), typeof(int) });
        if (m == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] CompTransporter.AddToTheToLoadList not found; cannot keep carried items on load.");
            return;
        }

        harmony.Patch(m, prefix: new HarmonyMethod(typeof(KeepCarriedItemsWhenLoadingPatch), nameof(AddToLoadList_Prefix)));
    }

    // 参数名需与原方法匹配（t/count），否则 Harmony 可能按名字绑定失败。
    private static void AddToLoadList_Prefix(TransferableOneWay t, int count)
    {
        _ = count;
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled ||
            !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        var pawn = t?.AnyThing as Pawn;
        if (pawn == null)
            return;

        var carried = pawn.carryTracker?.CarriedThing;
        if (ShuttleNoAutoDisembarkMod.Settings.debugTraceDisembarkBehavior)
        {
            var tm = Find.TickManager;
            Log.Message($"[ShuttleNoAutoDisembark][TRACE] loadlist pawn={pawn} id={pawn.thingIDNumber} tick={(tm == null ? -1 : tm.TicksGame)} carried={(carried == null ? "null" : carried.ToString())} job={(pawn.CurJobDef == null ? "null" : pawn.CurJobDef.defName)}");
        }
        if (carried == null)
            return;

        // 记录绑定：即便后续无法塞进背包，也能在到达卸载时“还给”该 Pawn。
        CarriedCargoBinder.RecordCarryOnLoad(pawn, carried);

        var inv = pawn.inventory?.innerContainer;
        if (inv == null)
            return;

        try
        {
            // 先把手持物放到脚下（从 carryTracker 容器移出）
            if (pawn.Spawned)
            {
                pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Direct, out var dropped, null);
                carried = dropped ?? carried;
            }

            if (carried == null)
                return;

            // 再从地图容器移除并塞进背包，避免进入运输舱容器。
            if (carried.Spawned)
                carried.DeSpawn();

            _ = inv.TryAddOrTransfer(carried, canMergeWithExistingStacks: true);
        }
        catch (Exception e)
        {
            Log.Warning($"[ShuttleNoAutoDisembark] Keep carried items on load failed: {e}");
        }
    }
}

