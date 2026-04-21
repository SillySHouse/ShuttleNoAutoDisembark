using HarmonyLib;
using RimWorld;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 手动卸货任务从队列移除时清理放行标记，避免 HashSet 泄漏。
/// </summary>
internal static class ManualUnloadLifecyclePatch
{
    public static void Apply(Harmony harmony)
    {
        var remove = AccessTools.Method(typeof(TransportShip), nameof(TransportShip.RemoveJob));
        if (remove != null)
        {
            harmony.Patch(remove, postfix: new HarmonyMethod(typeof(ManualUnloadLifecyclePatch), nameof(RemoveJob_Postfix)));
        }
    }

    private static void RemoveJob_Postfix(TransportShip __instance, ShipJob job)
    {
        _ = __instance;
        if (job is ShipJob_Unload unload)
            ManualUnloadBypass.Clear(unload);
    }
}
