using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

internal static class ThingSignature
{
    // 不包含 stackCount：避免“拆分堆叠/重新生成 Thing”导致对不上
    public static string Build(Thing thing)
    {
        try
        {
            if (thing?.def == null)
                return null;

            var defName = thing.def.defName ?? "null";
            var stuff = thing.Stuff?.defName ?? "null";
            var hp = thing.HitPoints;

            var qc = thing.TryGetComp<CompQuality>();
            var quality = qc == null ? "none" : qc.Quality.ToString();

            var typeName = thing.GetType().Name ?? "null";
            return $"{typeName}|{defName}|{stuff}|hp={hp}|q={quality}";
        }
        catch
        {
            return null;
        }
    }
}

