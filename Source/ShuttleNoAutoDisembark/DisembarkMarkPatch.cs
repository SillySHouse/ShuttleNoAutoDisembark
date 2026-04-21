using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 在 Pawn 从玩家穿梭机下机时标记一段时间，用于阻止自动 UnloadYourInventory。
/// </summary>
internal static class DisembarkMarkPatch
{
    // 60000 tick ≈ 1 天，足够覆盖“下机后过一会儿才开始卸包”的情况
    private const int ProtectTicks = 60000;

    public static void Apply(Harmony harmony)
    {
        var unloadType = AccessTools.TypeByName("RimWorld.ShipJob_Unload");
        var unloadThingFromShuttle = AccessTools.Method(
            unloadType,
            "UnloadThingFromShuttle",
            new[] { typeof(TransportShip), typeof(Thing), typeof(List<Thing>), typeof(bool) });

        if (unloadThingFromShuttle == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] ShipJob_Unload.UnloadThingFromShuttle not found; cannot mark disembark.");
            return;
        }

        harmony.Patch(
            unloadThingFromShuttle,
            postfix: new HarmonyMethod(typeof(DisembarkMarkPatch), nameof(UnloadThingFromShuttle_Postfix)));
    }

    private static void UnloadThingFromShuttle_Postfix(TransportShip ship, Thing thingToDrop)
    {
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled ||
            !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        if (ship?.shipThing?.Faction != Faction.OfPlayer)
            return;

        if (!ShuttleUnloadTarget.Matches(ship, out _))
            return;

        if (thingToDrop is Pawn pawn)
        {
            DisembarkRecentTracker.Mark(pawn, ProtectTicks);
            DisembarkBehaviorTracer.Register(pawn);
            CarriedCargoBinder.NotifyUnloadedPawn(pawn);
            PersonalCargoBinder.NotifyUnloadedPawn(pawn);
            return;
        }

        // 如果绑定的“手持物”作为货物被卸下，记录下来等待对应 Pawn 出舱后归还
        CarriedCargoBinder.NotifyUnloadedThing(thingToDrop);
        PersonalCargoBinder.NotifyUnloadedThing(thingToDrop);
    }
}

