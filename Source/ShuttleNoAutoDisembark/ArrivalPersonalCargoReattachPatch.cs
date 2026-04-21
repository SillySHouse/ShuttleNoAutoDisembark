using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 世界地图到达落地（DropShuttle）时：把已记录为“个人物品”的 Thing 从穿梭机货物容器转回对应 Pawn（背包/随身容器）。
/// 这样即使被暂时当作“穿梭机货物”转移，也不会在落地后被卸到地上。
/// </summary>
internal static class ArrivalPersonalCargoReattachPatch
{
    private static readonly List<MethodInfo> PatchedMethods = new List<MethodInfo>();

    public static void Apply(Harmony harmony)
    {
        var t = AccessTools.TypeByName("RimWorld.Planet.TransportersArrivalActionUtility");
        if (t == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] TransportersArrivalActionUtility type not found; cannot reattach personal cargo on arrival.");
            return;
        }

        var methods = AccessTools.GetDeclaredMethods(t);
        if (methods == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] TransportersArrivalActionUtility has no declared methods; cannot reattach personal cargo on arrival.");
            return;
        }

        var patchedAny = false;
        for (var i = 0; i < methods.Count; i++)
        {
            var m = methods[i];
            if (m == null) continue;
            if (m.Name != "DropShuttle") continue;

            harmony.Patch(m, postfix: new HarmonyMethod(typeof(ArrivalPersonalCargoReattachPatch), nameof(DropShuttle_Postfix)));
            PatchedMethods.Add(m);
            patchedAny = true;
        }

        if (!patchedAny)
            Log.Warning("[ShuttleNoAutoDisembark] TransportersArrivalActionUtility.DropShuttle not found (no overloads); cannot reattach personal cargo on arrival.");
        else
            Log.Message($"[ShuttleNoAutoDisembark] Arrival reattach patch installed. DropShuttle overloads patched={PatchedMethods.Count}");
    }

    private static void DropShuttle_Postfix(object transporter, Map map)
    {
        _ = map;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        try
        {
            var perfOn = ShuttleNoAutoDisembarkMod.Settings.debugArrivalReattachPerf;
            var startMs = perfOn ? DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond : 0;
            var moved = 0;
            var scanned = 0;

            // transporter 是 RimWorld.ActiveTransporterInfo（用 object 避免强依赖签名）
            var infoType = transporter?.GetType();
            if (infoType == null)
                return;

            var shuttleField = AccessTools.Field(infoType, "shuttle");
            var shuttle = shuttleField?.GetValue(transporter) as Thing;
            if (shuttle is not ThingWithComps twc)
                return;

            // 只处理穿梭机
            var defName = twc.def?.defName ?? string.Empty;
            if (defName != "PassengerShuttle" && twc.TryGetComp<CompShuttle>() == null)
                return;

            // 获取货物容器（CompTransporter.innerContainer）
            var compTransporter = twc.TryGetComp<CompTransporter>();
            var inner = compTransporter?.innerContainer;
            if (inner == null || inner.Count == 0)
                return;

            // 先把容器内的 pawn 建个索引（thingIDNumber -> Pawn）
            var pawns = new Dictionary<int, Pawn>();
            for (var i = 0; i < inner.Count; i++)
            {
                if (inner[i] is Pawn p)
                    pawns[p.thingIDNumber] = p;
            }

            // 遍历非 pawn 物品：若属于某 pawn，则转回 pawn.inventory
            for (var i = inner.Count - 1; i >= 0; i--)
            {
                var thing = inner[i];
                if (thing == null || thing is Pawn)
                    continue;

                scanned++;
                if (!PersonalCargoBinder.TryGetBoundPawnId(thing.thingIDNumber, out var pawnId) &&
                    !PersonalCargoBinder.TryGetBoundPawnIdBySignature(thing, out pawnId))
                    continue;

                if (!pawns.TryGetValue(pawnId, out var pawn))
                    continue;

                var inv = pawn.inventory?.innerContainer;
                if (inv == null)
                    continue;

                // 从运输舱容器转移到 pawn 背包；失败则保持原状
                if (inner.TryTransferToContainer(thing, inv, canMergeWithExistingStacks: true))
                    moved++;
            }

            if (perfOn)
            {
                var endMs = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
                Log.Message($"[ShuttleNoAutoDisembark][PERF] arrival-reattach ms={(endMs - startMs)} scanned={scanned} moved={moved} innerCount={inner.Count}");
            }
        }
        catch (Exception e)
        {
            Log.Warning($"[ShuttleNoAutoDisembark] Reattach personal cargo on arrival failed: {e}");
        }
    }
}

