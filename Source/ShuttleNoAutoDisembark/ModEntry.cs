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

        // 穿梭机上显示哪些按钮
        listing.GapLine();
        listing.Label("ShuttleNoAutoDisembark.Setting.Section.Buttons".Translate());
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.ShowAutoUnloadHome".Translate(),
            ref Settings.showAutoUnloadHome);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.ShowAutoUnloadAway".Translate(),
            ref Settings.showAutoUnloadAway);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.ShowUnloadAllPassengers".Translate(),
            ref Settings.showUnloadAllPassengers);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.ShowUnloadAllCargo".Translate(),
            ref Settings.showUnloadAllCargo);

        // 着陆自动卸载：与「殖民地内／外自动卸载」按钮里的开关是同一份设置
        listing.GapLine();
        listing.Label("ShuttleNoAutoDisembark.Setting.Section.AutoUnload".Translate());
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.AutoUnloadCargoHome".Translate(),
            ref Settings.autoUnloadCargoHome);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.AutoUnloadPawnsHome".Translate(),
            ref Settings.autoUnloadPawnsHome);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.AutoUnloadCargoAway".Translate(),
            ref Settings.autoUnloadCargoAway);
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.AutoUnloadPawnsAway".Translate(),
            ref Settings.autoUnloadPawnsAway);

        listing.GapLine();
        listing.CheckboxLabeled(
            "ShuttleNoAutoDisembark.Setting.KeepCarriedItemsOnDisembark".Translate(),
            ref Settings.keepCarriedItemsOnDisembark);

        listing.End();

        Settings.Write();
    }
}
