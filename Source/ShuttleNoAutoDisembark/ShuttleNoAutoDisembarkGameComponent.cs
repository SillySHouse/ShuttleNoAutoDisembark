using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 用于清理“下机保护窗口”等临时状态，避免静态字典无限增长。
/// </summary>
internal sealed class ShuttleNoAutoDisembarkGameComponent : GameComponent
{
    public ShuttleNoAutoDisembarkGameComponent(Game game) { }

    public override void GameComponentTick()
    {
        DisembarkRecentTracker.CleanupExpired();
        DisembarkBehaviorTracer.Tick();
    }
}

