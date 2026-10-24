using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 在带 <see cref="CompShuttle"/> 的玩家船体上增加：自动卸载开关、卸所有乘客、卸所有货物。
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

        if (ShuttleNoAutoDisembarkMod.Settings.showAutoUnloadToggle)
        {
            yield return new Command_Toggle
            {
                isActive = () => !ShuttleNoAutoDisembarkMod.Settings.interceptLandingUnload,
                defaultLabel = (!ShuttleNoAutoDisembarkMod.Settings.interceptLandingUnload
                        ? "ShuttleNoAutoDisembark.Gizmo.AutoUnload.Enable"
                        : "ShuttleNoAutoDisembark.Gizmo.AutoUnload.Disable").Translate(),
                defaultDesc = "ShuttleNoAutoDisembark.Gizmo.AutoUnload.Desc".Translate(),
                icon = TexCommand.Install,
                toggleAction = () =>
                {
                    ShuttleNoAutoDisembarkMod.Settings.interceptLandingUnload =
                        !ShuttleNoAutoDisembarkMod.Settings.interceptLandingUnload;
                    ShuttleNoAutoDisembarkMod.Settings.Write();
                }
            };
        }

        if (ShuttleNoAutoDisembarkMod.Settings.showUnloadAllPassengers)
        {
            yield return new Command_Action
            {
                defaultLabel = "ShuttleNoAutoDisembark.Gizmo.UnloadAllPassengers".Translate(),
                defaultDesc = "ShuttleNoAutoDisembark.Gizmo.UnloadAllPassengers.Desc".Translate(),
                icon = TexCommand.DropCarriedPawn,
                action = () => TryForceManualUnload(ship, TransportShipDropMode.PawnsOnly)
            };
        }

        if (ShuttleNoAutoDisembarkMod.Settings.showUnloadAllCargo)
        {
            yield return new Command_Action
            {
                defaultLabel = "ShuttleNoAutoDisembark.Gizmo.UnloadAllCargo".Translate(),
                defaultDesc = "ShuttleNoAutoDisembark.Gizmo.UnloadAllCargo.Desc".Translate(),
                icon = TexCommand.SelectCarriedThing,
                action = () => TryForceManualUnload(ship, TransportShipDropMode.NonRequired)
            };
        }
    }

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

    private static void TryForceManualUnload(TransportShip ship, TransportShipDropMode mode)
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
            ManualUnloadBypass.Register(
                activeUnload,
                mode == TransportShipDropMode.PawnsOnly ? ManualUnloadKind.Pawns : ManualUnloadKind.Items);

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
