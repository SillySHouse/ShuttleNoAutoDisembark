using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 原版 <see cref="JobGiver_UnloadYourInventory"/> 通过 <see cref="Pawn_InventoryTracker.FirstUnloadableThing"/> 选要卸的堆叠；
/// 若首选恰为本 Mod 绑定的「个人货」，则改为选下一个可卸堆叠，使卸包指令<strong>跳过</strong>绑定物（不依赖仅拦整段 Job）。
/// 逻辑与反编译版 <c>Pawn_InventoryTracker.FirstUnloadableThing</c> 对齐（含药物政策），在返回前排除绑定。
/// </summary>
internal static class FirstUnloadableThingSkipBoundPatch
{
    public static void Apply(Harmony harmony)
    {
        var getter = AccessTools.PropertyGetter(typeof(Pawn_InventoryTracker), nameof(Pawn_InventoryTracker.FirstUnloadableThing));
        if (getter == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] Pawn_InventoryTracker.FirstUnloadableThing getter not found.");
            return;
        }

        harmony.Patch(getter, postfix: new HarmonyMethod(typeof(FirstUnloadableThingSkipBoundPatch), nameof(FirstUnloadableThing_Postfix)));
    }

    private static void FirstUnloadableThing_Postfix(Pawn_InventoryTracker __instance, ref ThingCount __result)
    {
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        if (__instance == null)
            return;

        var pawn = __instance.pawn;
        if (pawn == null)
            return;

        if (__result.Thing == null)
            return;

        if (!ManualPickupBinder.IsPersonalManualPickupBoundTo(pawn, __result.Thing))
            return;

        __result = ComputeFirstUnloadableExcludingBound(__instance);
    }

    /// <summary>与原版 getter 同序遍历，但从不返回绑定到 <paramref name="inv"/>.pawn 的堆叠。</summary>
    private static ThingCount ComputeFirstUnloadableExcludingBound(Pawn_InventoryTracker inv)
    {
        var inner = inv.innerContainer;
        var pawn = inv.pawn;
        if (inner == null || inner.Count == 0)
            return default;

        if (pawn.drugs != null && pawn.drugs.CurrentPolicy != null)
        {
            var currentPolicy = pawn.drugs.CurrentPolicy;
            var tmpDrugsToKeep = new List<ThingDefCount>();
            for (var i = 0; i < currentPolicy.Count; i++)
            {
                if (currentPolicy[i].takeToInventory > 0)
                    tmpDrugsToKeep.Add(new ThingDefCount(currentPolicy[i].drug, currentPolicy[i].takeToInventory));
            }

            for (var j = 0; j < inner.Count; j++)
            {
                var t = inner[j];
                if (ManualPickupBinder.IsPersonalManualPickupBoundTo(pawn, t))
                    continue;

                if (!t.def.IsDrug)
                    return new ThingCount(t, t.stackCount);

                var num = -1;
                for (var k = 0; k < tmpDrugsToKeep.Count; k++)
                {
                    if (t.def == tmpDrugsToKeep[k].ThingDef)
                    {
                        num = k;
                        break;
                    }
                }

                if (num < 0)
                    return new ThingCount(t, t.stackCount);

                if (t.stackCount > tmpDrugsToKeep[num].Count)
                    return new ThingCount(t, t.stackCount - tmpDrugsToKeep[num].Count);

                tmpDrugsToKeep[num] = new ThingDefCount(tmpDrugsToKeep[num].ThingDef, tmpDrugsToKeep[num].Count - t.stackCount);
            }

            return default;
        }

        for (var j = 0; j < inner.Count; j++)
        {
            var t = inner[j];
            if (ManualPickupBinder.IsPersonalManualPickupBoundTo(pawn, t))
                continue;
            return new ThingCount(t, t.stackCount);
        }

        return default;
    }
}
