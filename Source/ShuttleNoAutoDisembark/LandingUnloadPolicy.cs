using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 按穿梭机所在地图（殖民地内／外）读取着陆自动卸载的两个开关。
/// </summary>
internal static class LandingUnloadPolicy
{
    /// <summary>着陆过程中船体还在 Skyfaller 里，用 MapHeld 取地图。</summary>
    public static bool IsHome(TransportShip ship) => ship?.shipThing?.MapHeld?.IsPlayerHome ?? false;

    public static void Get(TransportShip ship, out bool pawns, out bool cargo)
    {
        var s = ShuttleNoAutoDisembarkMod.Settings;
        var home = IsHome(ship);
        pawns = s.AutoUnloadPawns(home);
        cargo = s.AutoUnloadCargo(home);
    }

    public static bool AllowsAny(TransportShip ship)
    {
        Get(ship, out var p, out var c);
        return p || c;
    }
}
