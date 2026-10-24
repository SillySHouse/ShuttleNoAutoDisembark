using Verse;

namespace ShuttleNoAutoDisembark;

public sealed class ShuttleNoAutoDisembarkSettings : ModSettings
{
    /// <summary>总开关：关闭则着陆卸货逻辑与原版一致，本 Mod 其它行为仍可按需保留。</summary>
    public bool enabled = true;

    /// <summary>
    /// true：拦截客运穿梭机着陆后的自动卸货（需小人留在舱内时用手动按钮卸）。  
    /// false：着陆后按原版流程自动依次卸光舱内人与货。
    /// </summary>
    public bool interceptLandingUnload = true;

    /// <summary>是否显示「自动卸载」切换按钮。</summary>
    public bool showAutoUnloadToggle = true;

    /// <summary>是否显示「卸载所有乘客」按钮。</summary>
    public bool showUnloadAllPassengers = true;

    /// <summary>是否显示「卸载所有货物」按钮。</summary>
    public bool showUnloadAllCargo = true;

    /// <summary>小人从穿梭机卸载下船时是否保留其手持物（不把手持物当作货物卸下）。</summary>
    public bool keepCarriedItemsOnDisembark = true;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref enabled, "preventAutoDisembark", true);
        Scribe_Values.Look(ref interceptLandingUnload, "interceptLandingUnload", true);
        Scribe_Values.Look(ref showAutoUnloadToggle, "showAutoUnloadToggle", true);
        Scribe_Values.Look(ref showUnloadAllPassengers, "showUnloadAllPassengers", true);
        Scribe_Values.Look(ref showUnloadAllCargo, "showUnloadAllCargo", true);
        Scribe_Values.Look(ref keepCarriedItemsOnDisembark, "keepCarriedItemsOnDisembark", true);
        base.ExposeData();
    }
}
