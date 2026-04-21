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

    /// <summary>调试：输出下机/丢物拦截相关日志。</summary>
    public bool debugDisembarkCarryLogs = false;

    /// <summary>调试：输出着陆卸货拦截决策（限频）。</summary>
    public bool debugLandingInterceptLogs = false;

    /// <summary>调试：追踪小人下机后的行为（Job/手持物/位置变化）。</summary>
    public bool debugTraceDisembarkBehavior = false;

    /// <summary>调试：追踪“物品被加入穿梭机运输舱容器”的调用链（打印堆栈，限频）。</summary>
    public bool debugTraceTransporterTransfers = false;

    /// <summary>调试：统计一次落地回挂处理耗时与数量。</summary>
    public bool debugArrivalReattachPerf = false;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref enabled, "preventAutoDisembark", true);
        Scribe_Values.Look(ref interceptLandingUnload, "interceptLandingUnload", true);
        Scribe_Values.Look(ref showAutoUnloadToggle, "showAutoUnloadToggle", true);
        Scribe_Values.Look(ref showUnloadAllPassengers, "showUnloadAllPassengers", true);
        Scribe_Values.Look(ref showUnloadAllCargo, "showUnloadAllCargo", true);
        Scribe_Values.Look(ref keepCarriedItemsOnDisembark, "keepCarriedItemsOnDisembark", true);
        Scribe_Values.Look(ref debugDisembarkCarryLogs, "debugDisembarkCarryLogs", false);
        Scribe_Values.Look(ref debugLandingInterceptLogs, "debugLandingInterceptLogs", false);
        Scribe_Values.Look(ref debugTraceDisembarkBehavior, "debugTraceDisembarkBehavior", false);
        Scribe_Values.Look(ref debugTraceTransporterTransfers, "debugTraceTransporterTransfers", false);
        Scribe_Values.Look(ref debugArrivalReattachPerf, "debugArrivalReattachPerf", false);
        base.ExposeData();
    }
}
