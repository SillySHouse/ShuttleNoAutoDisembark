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
    /// <summary>原版 <see cref="JobGiver_UnloadYourInventory"/> 会在“旅途/穿梭机”后把背包里东西找地方放下；
    /// 本 tick 内 <see cref="BlockUnloadYourInventoryJobPatch"/> 会拦截。60000≈1 游戏日，过期后仍会卸包，故加长。</summary>
    internal const int ProtectTicks = 360000;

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
            CarriedCargoBinder.NotifyUnloadedPawn(pawn);
            return;
        }

        // 如果绑定的“手持物”作为货物被卸下，记录下来等待对应 Pawn 出舱后归还
        CarriedCargoBinder.NotifyUnloadedThing(thingToDrop);
    }
}

