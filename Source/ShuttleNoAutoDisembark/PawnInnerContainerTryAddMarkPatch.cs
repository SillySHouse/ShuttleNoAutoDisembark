using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// <c>Verse.AI.JobDriver_TakeInventory</c> 等对 <see cref="Pawn_InventoryTracker.innerContainer"/>（<see cref="ThingOwner"/>）
/// 的进格最终会走到 <c>NotifyAdded(Thing)</c>。部分版本的 <c>TryAdd(Thing,bool)</c> 为无体包装，Harmony 会报
/// <c>Method has no body</c>，故改挂 <see cref="ThingOwner.NotifyAdded"/>（成功加入后通知）。
/// 在 Owner 为 <see cref="Pawn_InventoryTracker"/> 时补做绑定。
/// </summary>
internal static class PawnInnerContainerTryAddMarkPatch
{
    private static readonly FieldInfo PawnField = AccessTools.Field(typeof(Pawn_InventoryTracker), "pawn");

    public static void Apply(Harmony harmony)
    {
        var m = FindNotifyAddedMethod();
        if (m == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] ThingOwner.NotifyAdded(Thing) not found; inner-container pickup binding disabled.");
            return;
        }

        harmony.Patch(m, postfix: new HarmonyMethod(typeof(PawnInnerContainerTryAddMarkPatch), nameof(AfterNotifyAdded)));
    }

    private static MethodInfo FindNotifyAddedMethod()
    {
        var tThing = typeof(Thing);
        foreach (var t in new[] { typeof(ThingOwner), AccessTools.TypeByName("Verse.ThingOwner`1") })
        {
            if (t is null) continue;
            var m = AccessTools.Method(t, "NotifyAdded", new[] { tThing });
            if (m is not null)
                return m;
        }
        return null;
    }

    private static void AfterNotifyAdded(ThingOwner __instance, Thing __0)
    {
        if (__instance == null)
            return;

        if (__instance.Owner is not Pawn_InventoryTracker tracker)
            return;

        var thing = __0;
        if (thing == null)
            return;

        // 登机等流程可能把客运穿梭机也走一次 NotifyAdded，避免对整艘船做绑定尝试
        if (IsNonBindableTransportLike(thing))
            return;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        if (thing.Destroyed)
            return;

        var pawn = PawnField?.GetValue(tracker) as Pawn;
        if (pawn == null)
            return;

        ManualPickupBinder.RecordIfManualPickup(pawn, thing);
    }

    private static bool IsNonBindableTransportLike(Thing thing)
    {
        if (thing is ThingWithComps twc && twc.TryGetComp<CompShuttle>() != null)
            return true;
        return thing.def?.defName == "PassengerShuttle";
    }
}
