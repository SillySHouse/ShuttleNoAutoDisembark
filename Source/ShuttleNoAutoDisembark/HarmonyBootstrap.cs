using System;
using HarmonyLib;
using Verse;

namespace ShuttleNoAutoDisembark;

internal static class HarmonyBootstrap
{
    private static bool _inited;

    public static void Init(string packageId)
    {
        if (_inited) return;
        _inited = true;

        var harmony = new Harmony(packageId + ".harmony");

        ApplySafe(harmony, PassengerShuttleUnloadPatch.Apply);
        ApplySafe(harmony, ShuttleManualUnloadGizmoPatch.Apply);
        ApplySafe(harmony, ManualUnloadLifecyclePatch.Apply);
        ApplySafe(harmony, ManualUnloadSpeedPatch.Apply);
        ApplySafe(harmony, DisembarkMarkPatch.Apply);
        ApplySafe(harmony, BlockUnloadYourInventoryJobPatch.Apply);
        ApplySafe(harmony, FirstUnloadableThingSkipBoundPatch.Apply);
        ApplySafe(harmony, KeepCarriedItemsWhenLoadingPatch.Apply);
        ApplySafe(harmony, FloatMenuManualPickupPatch.Apply);
        ApplySafe(harmony, OrderedPickupMarkPatch.Apply);
        ApplySafe(harmony, ManualPickupMarkPatch.Apply);
        ApplySafe(harmony, InventoryManualPickupMarkPatch.Apply);
        ApplySafe(harmony, PawnInnerContainerTryAddMarkPatch.Apply);
        ApplySafe(harmony, ArrivalPersonalCargoReattachPatch.Apply);
    }

    private static void ApplySafe(Harmony harmony, Action<Harmony> apply)
    {
        try
        {
            apply(harmony);
        }
        catch (Exception e)
        {
            Log.Error($"[ShuttleNoAutoDisembark] Harmony patch failed: {e}");
        }
    }
}
