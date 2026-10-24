using System.Reflection;
using HarmonyLib;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// <c>JobDefOf.TakeInventory</c> 等常把目标直接加入 <see cref="Pawn_InventoryTracker.innerContainer"/>，
/// 不经过 <see cref="Pawn_CarryTracker.TryStartCarry"/>。在此补记一次“手动拾取”绑定，避免落地 <c>NOT BOUND</c>。
/// </summary>
internal static class InventoryManualPickupMarkPatch
{
    private static readonly FieldInfo PawnField = AccessTools.Field(typeof(Pawn_InventoryTracker), "pawn");

    public static void Apply(Harmony harmony)
    {
        var t = typeof(Pawn_InventoryTracker);
        var m1 = AccessTools.Method(t, nameof(Pawn_InventoryTracker.TryAddAndUnforbid));
        var m2 = AccessTools.Method(t, nameof(Pawn_InventoryTracker.TryAddItemNotForSale));
        if (m1 != null)
            harmony.Patch(m1, postfix: new HarmonyMethod(typeof(InventoryManualPickupMarkPatch), nameof(AfterTryAdd)));
        if (m2 != null)
            harmony.Patch(m2, postfix: new HarmonyMethod(typeof(InventoryManualPickupMarkPatch), nameof(AfterTryAdd)));
    }

    // 使用 __0：原方法形参为 item 等，Harmony 需按名匹配；索引绑定对多个重载一致。
    private static void AfterTryAdd(Pawn_InventoryTracker __instance, Thing __0)
    {
        var thing = __0;
        if (thing == null || thing.Destroyed)
            return;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        if (__instance == null || !__instance.Contains(thing))
            return;

        var pawn = PawnField?.GetValue(__instance) as Pawn;
        if (pawn == null)
            return;

        ManualPickupBinder.RecordIfManualPickup(pawn, thing);
    }
}
