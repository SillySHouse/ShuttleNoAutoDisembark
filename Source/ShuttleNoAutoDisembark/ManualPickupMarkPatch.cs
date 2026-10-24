using System;
using HarmonyLib;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 当 Pawn 成功开始手持一个 Thing 时，如果当前 Job 是 playerForced，则把该 Thing 标记为“手动拾取物品”。
/// </summary>
internal static class ManualPickupMarkPatch
{
    private static readonly System.Reflection.FieldInfo PawnField = AccessTools.Field(typeof(Pawn_CarryTracker), "pawn");

    public static void Apply(Harmony harmony)
    {
        // TryStartCarry(Thing) / TryStartCarry(Thing, int) 等重载：全部打 postfix，只在成功时记录。
        var methods = AccessTools.GetDeclaredMethods(typeof(Pawn_CarryTracker));
        if (methods == null) return;

        for (var i = 0; i < methods.Count; i++)
        {
            var m = methods[i];
            if (m == null) continue;
            if (m.Name != "TryStartCarry") continue;
            if (m.ReturnType != typeof(bool)) continue;

            var ps = m.GetParameters();
            if (ps == null || ps.Length == 0) continue;
            if (!typeof(Thing).IsAssignableFrom(ps[0].ParameterType)) continue;

            harmony.Patch(m, postfix: new HarmonyMethod(typeof(ManualPickupMarkPatch), nameof(TryStartCarry_Postfix)));
        }
    }

    // 通过 __args[0] 取 Thing，避免参数名不匹配导致 Harmony 绑定失败
    private static void TryStartCarry_Postfix(Pawn_CarryTracker __instance, bool __result, object[] __args)
    {
        if (!__result || __instance == null || __args == null || __args.Length == 0)
            return;

        if (__args[0] is not Thing thing)
            return;

        var pawn = PawnField?.GetValue(__instance) as Pawn;
        if (pawn == null)
            return;

        ManualPickupBinder.RecordIfManualPickup(pawn, thing);
    }
}

