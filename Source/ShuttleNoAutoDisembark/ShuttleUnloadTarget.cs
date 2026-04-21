using System;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 判断当前 <see cref="TransportShip"/> 是否应按「客运穿梭机」处理（跳过着陆自动卸人的那一轮 Drop）。
/// </summary>
internal static class ShuttleUnloadTarget
{
    private const string VanillaPassengerShuttleDefName = "PassengerShuttle";

    /// <returns>是否匹配；<paramref name="isVanillaPassengerShuttleDef"/> 为真表示按原版 PassengerShuttle 规则处理卸货模式。</returns>
    public static bool Matches(TransportShip transportShip, out bool isVanillaPassengerShuttleDef)
    {
        isVanillaPassengerShuttleDef = false;
        var thing = transportShip?.shipThing;
        if (thing?.def == null)
            return false;

        var defName = thing.def.defName;
        if (string.Equals(defName, VanillaPassengerShuttleDefName, StringComparison.Ordinal))
        {
            isVanillaPassengerShuttleDef = true;
            return true;
        }

        if (HasCompShuttle(thing))
            return true;

        if (ThingClassMentionsPassengerShuttle(thing.def))
            return true;

        return false;
    }

    public static bool ShouldBlockDropMode(int dropModeCode, bool isVanillaPassengerShuttleDef)
    {
        if (dropModeCode == (int)TransportShipDropMode.PawnsOnly)
            return true;

        // 从外部返回/不同任务下，卸载阶段可能是 All 或 NonRequired；两者都会把舱内内容卸出到地面。
        // 当启用“拦截着陆自动卸货”时，这里统一拦截，避免回家后自动卸人/卸货。
        return dropModeCode == (int)TransportShipDropMode.All ||
               dropModeCode == (int)TransportShipDropMode.NonRequired;
    }

    private static bool HasCompShuttle(Thing thing)
    {
        if (thing is not ThingWithComps twc)
            return false;

        var comps = twc.AllComps;
        if (comps == null)
            return false;

        for (var i = 0; i < comps.Count; i++)
        {
            var c = comps[i];
            if (c == null) continue;
            var n = c.GetType().Name;
            if (string.Equals(n, "CompShuttle", StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static bool ThingClassMentionsPassengerShuttle(ThingDef def)
    {
        var tc = def.thingClass;
        while (tc != null)
        {
            if ((tc.Name ?? string.Empty).IndexOf("PassengerShuttle", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            tc = tc.BaseType;
        }

        return false;
    }
}
