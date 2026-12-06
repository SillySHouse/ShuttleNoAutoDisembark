using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 在带 <see cref="CompShuttle"/> 的玩家船体上增加：殖民地内／外自动卸载设置、卸所有乘客、卸所有货物。
/// </summary>
internal static class ShuttleManualUnloadGizmoPatch
{
    private static readonly FieldInfo ShipJobsField = AccessTools.Field(typeof(TransportShip), "shipJobs");
    private static readonly FieldInfo CurJobField = AccessTools.Field(typeof(TransportShip), "curJob");
    private static readonly FieldInfo TransportShipOnJobField = AccessTools.Field(typeof(ShipJob), "transportShip");
    private static readonly FieldInfo UnloadDropModeField = AccessTools.Field(typeof(ShipJob_Unload), "dropMode");
    private static readonly FieldInfo UnloadUnforbidField = AccessTools.Field(typeof(ShipJob_Unload), "unforbidAll");

    public static void Apply(Harmony harmony)
    {
        var m = AccessTools.Method(typeof(CompShuttle), nameof(CompShuttle.CompGetGizmosExtra));
        if (m == null)
        {
            Log.Warning("[ShuttleNoAutoDisembark] CompShuttle.CompGetGizmosExtra not found.");
            return;
        }

        harmony.Patch(m, postfix: new HarmonyMethod(typeof(ShuttleManualUnloadGizmoPatch), nameof(CompGetGizmosExtra_Postfix)));
    }

    private static IEnumerable<Gizmo> CompGetGizmosExtra_Postfix(IEnumerable<Gizmo> __result, CompShuttle __instance)
    {
        if (__result != null)
        {
            foreach (var g in __result)
                yield return g;
        }

        if (__instance?.parent == null || __instance.parent.Map == null)
            yield break;

        if (__instance.parent.Faction != Faction.OfPlayer)
            yield break;

        var ship = AccessTools.Field(typeof(CompShuttle), "shipParent")?.GetValue(__instance) as TransportShip;
        if (ship == null || ship.Disposed)
            yield break;

        // 总开关关闭：不添加任何额外按钮（仅保留原版 __result）。
        if (!ShuttleNoAutoDisembarkMod.Settings.enabled)
            yield break;

        if (ShuttleNoAutoDisembarkMod.Settings.showAutoUnloadHome)
        {
            foreach (var g in AutoUnloadGizmos(home: true))
                yield return g;
        }

        if (ShuttleNoAutoDisembarkMod.Settings.showAutoUnloadAway)
        {
            foreach (var g in AutoUnloadGizmos(home: false))
                yield return g;
        }

        if (ShuttleNoAutoDisembarkMod.Settings.showUnloadAllPassengers)
        {
            yield return new Command_Action
            {
                defaultLabel = "ShuttleNoAutoDisembark.Gizmo.UnloadAllPassengers".Translate(),
                defaultDesc = "ShuttleNoAutoDisembark.Gizmo.UnloadAllPassengers.Desc".Translate(),
                icon = Icon("ManualUnloadPawns", TexCommand.DropCarriedPawn),
                groupKey = GroupKeyUnloadPawns,
                action = () => TryForceManualUnload(ship, TransportShipDropMode.PawnsOnly, ManualUnloadKind.Pawns)
            };
        }

        if (ShuttleNoAutoDisembarkMod.Settings.showUnloadAllCargo)
        {
            yield return new Command_Action
            {
                defaultLabel = "ShuttleNoAutoDisembark.Gizmo.UnloadAllCargo".Translate(),
                defaultDesc = "ShuttleNoAutoDisembark.Gizmo.UnloadAllCargo.Desc".Translate(),
                icon = Icon("ManualUnloadCargo", TexCommand.SelectCarriedThing),
                groupKey = GroupKeyUnloadCargo,
                action = () => TryForceManualUnload(ship, TransportShipDropMode.NonRequired, ManualUnloadKind.Items)
            };
        }
    }

    // 「殖民地内／外自动卸载设置」按钮是否展开。只是界面状态，不存盘；所有穿梭机共用。
    private static bool expandedHome;
    private static bool expandedAway;

    // 原版 Command.GroupsWith 在标签、图标、groupKey 都相同时把按钮合并成一个，点一下会对组里每个按钮都执行一次。
    // 殖民地内／外的开关标签和图标一样，必须用不同的 groupKey 分开；同一种按钮在多选穿梭机时照常合并。
    private const int GroupKeyBase = 0x5A4E_4400;
    private const int GroupKeyUnloadPawns = GroupKeyBase + 1;
    private const int GroupKeyUnloadCargo = GroupKeyBase + 2;
    private static int GroupKeyMain(bool home) => GroupKeyBase + (home ? 10 : 20);
    private static int GroupKeyCargo(bool home) => GroupKeyBase + (home ? 11 : 21);
    private static int GroupKeyPawns(bool home) => GroupKeyBase + (home ? 12 : 22);

    // 设置是全局的：多选穿梭机时合并后的按钮会对每艘都执行一次，同一帧只认第一次，否则选偶数艘等于没点。
    private static readonly Dictionary<int, int> LastActionFrame = new Dictionary<int, int>();

    private static bool FirstThisFrame(int groupKey)
    {
        var frame = Time.frameCount;
        if (LastActionFrame.TryGetValue(groupKey, out var last) && last == frame)
            return false;
        LastActionFrame[groupKey] = frame;
        return true;
    }

    // 自制图标（Textures/ShuttleNoAutoDisembark/，由 tools/make_gizmo_icons.py 生成）。
    private static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();

    /// <summary>须在主线程调用（ContentFinder）。贴图缺失时退回 <paramref name="fallback"/>。</summary>
    private static Texture2D Icon(string name, Texture2D fallback)
    {
        if (!IconCache.TryGetValue(name, out var tex))
        {
            tex = ContentFinder<Texture2D>.Get("ShuttleNoAutoDisembark/" + name, false);
            IconCache[name] = tex;
        }

        return tex ?? fallback;
    }

    /// <summary>
    /// 「殖民地内／外自动卸载设置」按钮：点击展开／收起，展开时紧跟着出现「自动卸货」「自动卸人」两个开关按钮。
    /// 展开时按钮带选中框，收起时无框；两个开关按钮右下角的角标表示状态：开启＝蓝色循环箭头，关闭＝禁止标志；
    /// 右上角的小房子表示归属（殖民地内／外），两套展开在一起时用来区分。
    /// </summary>
    private static IEnumerable<Gizmo> AutoUnloadGizmos(bool home)
    {
        var s = ShuttleNoAutoDisembarkMod.Settings;
        var expanded = home ? expandedHome : expandedAway;
        var scopeKey = home ? "Home" : "Away";
        var key = home ? "ShuttleNoAutoDisembark.Gizmo.AutoUnloadHome" : "ShuttleNoAutoDisembark.Gizmo.AutoUnloadAway";
        var scope = (home ? "ShuttleNoAutoDisembark.Gizmo.Scope.Home" : "ShuttleNoAutoDisembark.Gizmo.Scope.Away").Translate();
        var cargoOn = s.AutoUnloadCargo(home);
        var pawnsOn = s.AutoUnloadPawns(home);
        var cargoLine = "ShuttleNoAutoDisembark.Gizmo.AutoUnloadCargo".Translate(OnOff(cargoOn));
        var pawnsLine = "ShuttleNoAutoDisembark.Gizmo.AutoUnloadPawns".Translate(OnOff(pawnsOn));

        yield return new Command_Action
        {
            defaultLabel = key.Translate(),
            defaultDesc = (key + ".Desc").Translate() + "\n\n" + cargoLine + "\n" + pawnsLine,
            icon = Icon($"AutoUnload{scopeKey}_{(expanded ? "Expanded" : "Collapsed")}", TexCommand.Install),
            groupKey = GroupKeyMain(home),
            action = () =>
            {
                if (!FirstThisFrame(GroupKeyMain(home)))
                    return;
                if (home) expandedHome = !expandedHome;
                else expandedAway = !expandedAway;
            }
        };

        if (!expanded)
            yield break;

        yield return new Command_Action
        {
            defaultLabel = cargoLine,
            defaultDesc = "ShuttleNoAutoDisembark.Gizmo.AutoUnloadCargo.Desc".Translate(scope),
            icon = Icon($"AutoUnloadCargo_{scopeKey}_{(cargoOn ? "On" : "Off")}", TexCommand.SelectCarriedThing),
            groupKey = GroupKeyCargo(home),
            action = () =>
            {
                if (!FirstThisFrame(GroupKeyCargo(home)))
                    return;
                if (home) s.autoUnloadCargoHome = !s.autoUnloadCargoHome;
                else s.autoUnloadCargoAway = !s.autoUnloadCargoAway;
                s.Write();
            }
        };

        yield return new Command_Action
        {
            defaultLabel = pawnsLine,
            defaultDesc = "ShuttleNoAutoDisembark.Gizmo.AutoUnloadPawns.Desc".Translate(scope),
            icon = Icon($"AutoUnloadPawns_{scopeKey}_{(pawnsOn ? "On" : "Off")}", TexCommand.DropCarriedPawn),
            groupKey = GroupKeyPawns(home),
            action = () =>
            {
                if (!FirstThisFrame(GroupKeyPawns(home)))
                    return;
                if (home) s.autoUnloadPawnsHome = !s.autoUnloadPawnsHome;
                else s.autoUnloadPawnsAway = !s.autoUnloadPawnsAway;
                s.Write();
            }
        };
    }

    private static string OnOff(bool on) =>
        (on ? "ShuttleNoAutoDisembark.Gizmo.On" : "ShuttleNoAutoDisembark.Gizmo.Off").Translate();

    private static void PruneQueuedUnloadJobsExceptCurrent(TransportShip ship)
    {
        if (ship == null || ShipJobsField == null || CurJobField == null)
            return;

        var list = ShipJobsField.GetValue(ship) as IList;
        var cur = CurJobField.GetValue(ship) as ShipJob;
        if (list == null)
            return;

        var toRemove = new List<ShipJob>();
        foreach (var entry in list)
        {
            if (entry is ShipJob_Unload && !ReferenceEquals(entry, cur))
                toRemove.Add((ShipJob)entry);
        }

        foreach (var j in toRemove)
            ship.RemoveJob(j);
    }

    /// <param name="kind">只卸人、只卸货，或先卸完货再卸人（着陆自动卸载两项都开时）。</param>
    internal static void TryForceManualUnload(TransportShip ship, TransportShipDropMode mode, ManualUnloadKind kind)
    {
        try
        {
            if (ship == null || ship.Disposed)
                return;

            PruneQueuedUnloadJobsExceptCurrent(ship);

            var job = ShipJobMaker.MakeShipJob(ShipJobDefOf.Unload) as ShipJob_Unload;
            if (job == null)
            {
                Messages.Message("ShuttleNoAutoDisembark.Msg.CannotCreateUnloadJob".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }

            TransportShipOnJobField?.SetValue(job, ship);
            UnloadDropModeField?.SetValue(job, mode);
            if (UnloadUnforbidField != null)
                UnloadUnforbidField.SetValue(job, true);

            ship.ForceJob(job);

            var activeUnload = CurJobField?.GetValue(ship) as ShipJob_Unload ?? job;
            ManualUnloadBypass.Register(activeUnload, kind);

            // TryStart 的时点还没有 Register，那里的立即排空会跳过本任务，所以这里补一次。
            ManualUnloadSpeedPatch.DrainNow(activeUnload);
        }
        catch (Exception e)
        {
            Log.Error($"[ShuttleNoAutoDisembark] Manual unload failed: {e}");
            Messages.Message("ShuttleNoAutoDisembark.Msg.ManualUnloadFailed".Translate(), MessageTypeDefOf.RejectInput);
        }
    }
}
