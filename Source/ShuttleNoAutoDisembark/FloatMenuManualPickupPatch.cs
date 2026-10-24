using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 从右键菜单（FloatMenu）入口识别“玩家手动拾取”：
/// - 包装拾取/拿起类选项的 action，在执行前 Arm(pawn)。
/// - 不依赖 JobDef / playerForced / ordered job。
/// </summary>
internal static class FloatMenuManualPickupPatch
{
    public static void Apply(Harmony harmony)
    {
        var t = AccessTools.TypeByName("RimWorld.FloatMenuMakerMap");
        if (t == null) return;

        var methods = AccessTools.GetDeclaredMethods(t);
        if (methods == null) return;

        for (var i = 0; i < methods.Count; i++)
        {
            var m = methods[i];
            if (m == null) continue;
            if (m.Name != "AddHumanlikeOrders") continue;
            harmony.Patch(m, postfix: new HarmonyMethod(typeof(FloatMenuManualPickupPatch), nameof(AddHumanlikeOrders_Postfix)));
        }
    }

    private static void AddHumanlikeOrders_Postfix(Vector3 clickPos, Pawn pawn, List<FloatMenuOption> opts)
    {
        _ = clickPos;
        if (pawn == null || opts == null || opts.Count == 0)
            return;

        if (!ShuttleNoAutoDisembarkMod.Settings.enabled || !ShuttleNoAutoDisembarkMod.Settings.keepCarriedItemsOnDisembark)
            return;

        for (var i = 0; i < opts.Count; i++)
        {
            var o = opts[i];
            if (o == null || o.action == null)
                continue;

            var label = o.Label;
            if (string.IsNullOrEmpty(label))
                continue;

            // 多语言粗匹配：拾取/拿起/pick up/pickup
            var l = label.ToLowerInvariant();
            var looksLikePickup =
                l.Contains("pick up") || l.Contains("pickup") ||
                label.Contains("拾取") || label.Contains("拿起") || label.Contains("捡起") ||
                label.Contains("撿起") || label.Contains("拿起");

            if (!looksLikePickup)
                continue;

            var old = o.action;
            o.action = () =>
            {
                try
                {
                    ManualPickupNextCarryTracker.Arm(pawn);
                }
                catch { /* ignore */ }
                old();
            };
        }
    }
}

