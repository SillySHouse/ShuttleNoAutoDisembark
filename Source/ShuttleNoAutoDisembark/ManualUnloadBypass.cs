using System.Collections.Generic;
using RimWorld;

namespace ShuttleNoAutoDisembark;

internal enum ManualUnloadKind
{
    Pawns,
    Items
}

/// <summary>
/// 手动卸货入队的 <see cref="ShipJob_Unload"/> 会多次调用 <c>Drop()</c>；须在任务结束前一直放行，不能只做一次 Consume。
/// </summary>
internal static class ManualUnloadBypass
{
    private static readonly HashSet<ShipJob_Unload> Pending = new HashSet<ShipJob_Unload>();
    private static readonly Dictionary<ShipJob_Unload, ManualUnloadKind> Kind = new Dictionary<ShipJob_Unload, ManualUnloadKind>();

    public static void Register(ShipJob_Unload job, ManualUnloadKind kind)
    {
        if (job == null)
            return;
        Pending.Add(job);
        Kind[job] = kind;
    }

    public static bool IsManualJob(ShipJob_Unload job) => job != null && Pending.Contains(job);

    public static bool IsManualItemsOnly(ShipJob_Unload job) =>
        job != null && Kind.TryGetValue(job, out var k) && k == ManualUnloadKind.Items;

    public static void Clear(ShipJob_Unload job)
    {
        if (job == null)
            return;
        Pending.Remove(job);
        Kind.Remove(job);
    }
}
