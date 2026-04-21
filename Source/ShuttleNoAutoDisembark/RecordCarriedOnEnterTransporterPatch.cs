using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 覆盖“不是通过装载清单 AddToTheToLoadList 进入运输舱”的路径：
/// 当 Pawn 实际进入 CompTransporter 容器时，记录其手持物绑定关系。
/// </summary>
internal static class RecordCarriedOnEnterTransporterPatch
{
    public static void Apply(Harmony harmony)
    {
        var m1 = AccessTools.Method(typeof(CompTransporter), nameof(CompTransporter.Notify_ThingAdded), new[] { typeof(Thing) });
        if (m1 != null)
            harmony.Patch(m1, prefix: new HarmonyMethod(typeof(RecordCarriedOnEnterTransporterPatch), nameof(NotifyThingAdded_Prefix)));

        var m2 = AccessTools.Method(typeof(CompTransporter), nameof(CompTransporter.Notify_ThingAddedAndMergedWith), new[] { typeof(Thing), typeof(int) });
        if (m2 != null)
            harmony.Patch(m2, prefix: new HarmonyMethod(typeof(RecordCarriedOnEnterTransporterPatch), nameof(NotifyThingAddedAndMergedWith_Prefix)));
    }

    // 参数名需与原方法匹配（t），否则 Harmony 可能按名字绑定失败。
    private static void NotifyThingAdded_Prefix(CompTransporter __instance, Thing t)
    {
        TryRecord(t);
    }

    private static void NotifyThingAddedAndMergedWith_Prefix(CompTransporter __instance, Thing t, int mergedCount)
    {
        _ = mergedCount;
        TryRecord(t);
    }

    private static void TryRecord(Thing thing)
    {
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled ||
            !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        if (thing is not Pawn pawn)
            return;

        // 记录“个人物品”绑定（不依赖 carryTracker）
        PersonalCargoBinder.RecordPersonalThings(pawn);
    }
}

