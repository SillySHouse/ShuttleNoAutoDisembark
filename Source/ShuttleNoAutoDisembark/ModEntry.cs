using Verse;
using UnityEngine;

namespace ShuttleNoAutoDisembark;

public sealed class ShuttleNoAutoDisembarkMod : Mod
{
    public static ShuttleNoAutoDisembarkSettings Settings { get; private set; } = null!;

    public ShuttleNoAutoDisembarkMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<ShuttleNoAutoDisembarkSettings>();
        HarmonyBootstrap.Init(content?.PackageIdPlayerFacing ?? "houshasha.juststayinthepassengershuttle");
    }

    public override string SettingsCategory()
    {
        return "ShuttleNoAutoDisembark.ModName".Translate();
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);

        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.Enabled".Translate(),
            ref Settings.enabled);

        // 关闭总开关时：停用所有功能并隐藏其它设置项，但保留之前的子选项勾选状态（下次开启时记忆）。
        if (!Settings.enabled)
        {
            // 同时隐藏所有其他设置项（只保留总开关）。
            listing.End();
            Settings.Write();
            return;
        }

        listing.Gap(8f);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.ShowAutoUnloadToggle".Translate(),
            ref Settings.showAutoUnloadToggle);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.ShowUnloadAllPassengers".Translate(),
            ref Settings.showUnloadAllPassengers);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.ShowUnloadAllCargo".Translate(),
            ref Settings.showUnloadAllCargo);

        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.KeepCarriedItemsOnDisembark".Translate(),
            ref Settings.keepCarriedItemsOnDisembark);

        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.DebugLandingInterceptLogs".Translate(),
            ref Settings.debugLandingInterceptLogs);

        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.DebugTraceDisembarkBehavior".Translate(),
            ref Settings.debugTraceDisembarkBehavior);

        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.DebugTraceTransporterTransfers".Translate(),
            ref Settings.debugTraceTransporterTransfers);

        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.DebugDisembarkCarryLogs".Translate(),
            ref Settings.debugDisembarkCarryLogs);

        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.DebugArrivalReattachPerf".Translate(),
            ref Settings.debugArrivalReattachPerf);

        listing.End();

        Settings.Write();
    }
}
