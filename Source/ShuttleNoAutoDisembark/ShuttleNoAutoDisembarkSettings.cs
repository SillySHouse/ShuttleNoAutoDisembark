using Verse;

namespace ShuttleNoAutoDisembark;

public sealed class ShuttleNoAutoDisembarkSettings : ModSettings
{
    /// <summary>总开关：关闭则着陆卸货逻辑与原版一致，本 Mod 其它行为仍可按需保留。</summary>
    public bool enabled = true;

    // 着陆自动卸载，按「殖民地内／殖民地外」×「卸人／卸货」分开四个开关。
    // 全关＝拦截着陆卸载（只能手动卸）；全开＝着陆后卸光人与货。
    // 只开一项时，着陆后自动执行对应的手动卸载（与点「卸载所有乘客／货物」按钮相同）。
    // 「殖民地内」指玩家家园地图（Map.IsPlayerHome）。

    /// <summary>殖民地内：着陆自动卸人。</summary>
    public bool autoUnloadPawnsHome;

    /// <summary>殖民地内：着陆自动卸货。</summary>
    public bool autoUnloadCargoHome;

    /// <summary>殖民地外：着陆自动卸人。</summary>
    public bool autoUnloadPawnsAway;

    /// <summary>殖民地外：着陆自动卸货。</summary>
    public bool autoUnloadCargoAway;

    public bool AutoUnloadPawns(bool home) => home ? autoUnloadPawnsHome : autoUnloadPawnsAway;

    public bool AutoUnloadCargo(bool home) => home ? autoUnloadCargoHome : autoUnloadCargoAway;

    /// <summary>是否显示「殖民地内自动卸载」设置按钮。</summary>
    public bool showAutoUnloadHome = true;

    /// <summary>是否显示「殖民地外自动卸载」设置按钮。</summary>
    public bool showAutoUnloadAway = true;

    /// <summary>是否显示「卸载所有乘客」按钮。</summary>
    public bool showUnloadAllPassengers = true;

    /// <summary>是否显示「卸载所有货物」按钮。</summary>
    public bool showUnloadAllCargo = true;

    /// <summary>小人从穿梭机卸载下船时是否保留其手持物（不把手持物当作货物卸下）。</summary>
    public bool keepCarriedItemsOnDisembark = true;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref enabled, "preventAutoDisembark", true);
        // 旧版只有一个总开关 interceptLandingUnload（true＝禁止自动卸载）。
        // 读旧配置时用它作为四个新开关的默认值，升级后玩家原来的选择不变。
        var legacyIntercept = true;
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            Scribe_Values.Look(ref legacyIntercept, "interceptLandingUnload", true);
        var legacyAuto = !legacyIntercept;
        Scribe_Values.Look(ref autoUnloadPawnsHome, "autoUnloadPawnsHome", legacyAuto, true);
        Scribe_Values.Look(ref autoUnloadCargoHome, "autoUnloadCargoHome", legacyAuto, true);
        Scribe_Values.Look(ref autoUnloadPawnsAway, "autoUnloadPawnsAway", legacyAuto, true);
        Scribe_Values.Look(ref autoUnloadCargoAway, "autoUnloadCargoAway", legacyAuto, true);
        // 旧版两个按钮共用一个显示开关 showAutoUnloadToggle，读旧配置时作为两个新开关的默认值。
        var legacyShowToggle = true;
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            Scribe_Values.Look(ref legacyShowToggle, "showAutoUnloadToggle", true);
        Scribe_Values.Look(ref showAutoUnloadHome, "showAutoUnloadHome", legacyShowToggle, true);
        Scribe_Values.Look(ref showAutoUnloadAway, "showAutoUnloadAway", legacyShowToggle, true);
        Scribe_Values.Look(ref showUnloadAllPassengers, "showUnloadAllPassengers", true);
        Scribe_Values.Look(ref showUnloadAllCargo, "showUnloadAllCargo", true);
        Scribe_Values.Look(ref keepCarriedItemsOnDisembark, "keepCarriedItemsOnDisembark", true);
        base.ExposeData();
    }
}
