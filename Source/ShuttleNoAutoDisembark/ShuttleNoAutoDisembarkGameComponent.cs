using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 用于清理“下机保护窗口”等临时状态，避免静态字典无限增长。
/// </summary>
internal sealed class ShuttleNoAutoDisembarkGameComponent : GameComponent
{
    /// <summary>
    /// <see cref="Game"/> 在开新档和读取存档时都一定会被创建。
    /// 静态字典用 thingIDNumber / pawnId 做键，而这些值每个存档都会重新分配，
    /// 跨存档保留就会误用到另一个存档里无关的 Pawn 上。所以在这里全部清空。
    /// </summary>
    public ShuttleNoAutoDisembarkGameComponent(Game game)
    {
        DisembarkRecentTracker.ClearAll();
        ManualUnloadBypass.ClearAll();
        CarriedCargoBinder.ClearAll();
        ManualPickupBinder.ClearAll();
        ManualPickupNextCarryTracker.ClearAll();
        OrderedPickupTracker.ClearAll();
        PassengerShuttleUnloadPatch.ClearAll();
        ManualUnloadSpeedPatch.ClearAll();
    }

    public override void GameComponentTick()
    {
        DisembarkRecentTracker.CleanupExpired();
    }
}

