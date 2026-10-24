using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 捕捉“玩家下达的 ordered job”，把该 job 的目标 Thing 记录为“待标记手动拾取物品”。
/// </summary>
internal static class OrderedPickupMarkPatch
{
    private static readonly System.Reflection.FieldInfo PawnField = AccessTools.Field(typeof(Pawn_JobTracker), "pawn");

    public static void Apply(Harmony harmony)
    {
        // 不同版本 TryTakeOrderedJob 可能有不同签名：这里对所有重载都打补丁，避免“静默失效”。
        var methods = AccessTools.GetDeclaredMethods(typeof(Pawn_JobTracker));
        if (methods == null) return;

        for (var i = 0; i < methods.Count; i++)
        {
            var m = methods[i];
            if (m == null) continue;
            if (m.Name != "TryTakeOrderedJob") continue;
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(OrderedPickupMarkPatch), nameof(TryTakeOrderedJob_Prefix)));
        }
    }

    // 用 __args 提取 Job，避免参数名/签名不一致导致 Harmony 绑定失败。
    private static void TryTakeOrderedJob_Prefix(Pawn_JobTracker __instance, object[] __args)
    {
        if (__instance == null || __args == null)
            return;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        Job job = null;
        for (var i = 0; i < __args.Length; i++)
        {
            if (__args[i] is Job j)
            {
                job = j;
                break;
            }
        }
        if (job == null)
            return;

        var pawn = PawnField?.GetValue(__instance) as Pawn;
        if (pawn == null)
            return;

        var thing = job.targetA.Thing;
        if (thing == null)
            return;

        // 上穿梭机(EnterTransporter) 等也会走 TryTakeOrderedJob，若仍 MarkOrdered 会覆盖
        // 之前 TakeInventory 记录的 pending 签名，导致落地时 “NOT BOUND”。只跟踪“装包/拾取”类 job。
        if (!IsPickupStyleOrderedJob(job))
            return;

        OrderedPickupTracker.MarkOrdered(pawn, thing);
    }

    /// <summary>与 <see cref="ManualPickupBinder"/> 里对 JobDef 的兜底识别对齐，避免 EnterTransporter 等覆盖 pending。</summary>
    private static bool IsPickupStyleOrderedJob(Job job)
    {
        if (job?.def == null)
            return false;

        if (job.def == JobDefOf.TakeInventory)
            return true;

        var dn = job.def.defName ?? string.Empty;
        if (dn.IndexOf("PickUp", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (dn.IndexOf("Pickup", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (dn.IndexOf("HaulToInventory", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (dn.IndexOf("TakeInventory", StringComparison.OrdinalIgnoreCase) >= 0) return true;

        return false;
    }
}

