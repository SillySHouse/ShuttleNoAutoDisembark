using HarmonyLib;
using RimWorld;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 覆盖“通过装载清单 AddToTheToLoadList”这条路径：当 Pawn 被加入装载清单时记录其个人物品绑定。
/// 只做记录，不改变装载/丢弃逻辑。
/// </summary>
internal static class RecordPersonalOnLoadListPatch
{
    public static void Apply(Harmony harmony)
    {
        var m = AccessTools.Method(typeof(CompTransporter), nameof(CompTransporter.AddToTheToLoadList),
            new[] { typeof(TransferableOneWay), typeof(int) });
        if (m == null)
            return;

        harmony.Patch(m, prefix: new HarmonyMethod(typeof(RecordPersonalOnLoadListPatch), nameof(AddToLoadList_Prefix)));
    }

    // 参数名需与原方法匹配（t/count），否则 Harmony 可能按名字绑定失败。
    private static void AddToLoadList_Prefix(TransferableOneWay t, int count)
    {
        _ = count;
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled ||
            !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        if (t?.AnyThing is Verse.Pawn pawn)
            PersonalCargoBinder.RecordPersonalThings(pawn);
    }
}

