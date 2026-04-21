using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace ShuttleNoAutoDisembark;

/// <summary>
/// 通用“个人货物绑定”：记录某 Pawn 的个人物品 thingID（含背包/可反射到的额外容器）。
/// 若这些 Thing 在跨地图后被当作穿梭机货物卸下，则在 Pawn 出舱时归还。
/// </summary>
internal static class PersonalCargoBinder
{
    // thingId -> pawnId
    private static readonly Dictionary<int, int> PawnIdByThingId = new Dictionary<int, int>();

    // signature -> pawnId (>=0 unique, -1 ambiguous). Used when thingID changes due to merge/rebuild.
    private static readonly Dictionary<string, int> PawnIdByThingSignature = new Dictionary<string, int>();

    // 反射缓存：type -> ThingOwner 字段列表（避免每次扫描都 GetFields）
    private static readonly Dictionary<Type, FieldInfo[]> ThingOwnerFieldsByType = new Dictionary<Type, FieldInfo[]>();

    // 限频：同一 pawn 在短时间内不重复做深度扫描
    private static readonly Dictionary<int, int> LastScanTickByPawnId = new Dictionary<int, int>();

    // pawnId -> pending things
    private static readonly Dictionary<int, List<Thing>> PendingByPawnId = new Dictionary<int, List<Thing>>();

    // pawnId -> recently unloaded pawn (for fast reattach; avoids scanning AllThings)
    private static readonly Dictionary<int, Pawn> RecentlyUnloadedPawnById = new Dictionary<int, Pawn>();
    private static readonly Dictionary<int, int> RecentlyUnloadedPawnUntilTickById = new Dictionary<int, int>();

    private static readonly object LockObj = new object();

    public static bool TryGetBoundPawnId(int thingId, out int pawnId)
    {
        lock (LockObj)
            return PawnIdByThingId.TryGetValue(thingId, out pawnId);
    }

    public static bool TryGetBoundPawnIdBySignature(Thing thing, out int pawnId)
    {
        pawnId = 0;
        if (thing == null)
            return false;

        var sig = BuildSignature(thing);
        if (sig == null)
            return false;

        lock (LockObj)
        {
            if (!PawnIdByThingSignature.TryGetValue(sig, out var pid))
                return false;
            if (pid <= 0)
                return false;
            pawnId = pid;
            return true;
        }
    }

    public static void RecordPersonalThings(Pawn pawn)
    {
        if (pawn == null)
            return;

        // 限频：同一 pawn 60 tick 内只扫描一次
        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;
        if (now >= 0)
        {
            lock (LockObj)
            {
                if (LastScanTickByPawnId.TryGetValue(pawn.thingIDNumber, out var last) && now - last < 60)
                    return;
                LastScanTickByPawnId[pawn.thingIDNumber] = now;
            }
        }

        var count = 0;
        foreach (var t in EnumeratePersonalThings(pawn))
        {
            if (t == null) continue;
            lock (LockObj)
            {
                PawnIdByThingId[t.thingIDNumber] = pawn.thingIDNumber;
                var sig = BuildSignature(t);
                if (sig != null)
                {
                    if (!PawnIdByThingSignature.TryGetValue(sig, out var existing))
                        PawnIdByThingSignature[sig] = pawn.thingIDNumber;
                    else if (existing != pawn.thingIDNumber)
                        PawnIdByThingSignature[sig] = -1; // ambiguous across pawns
                }
            }
            count++;
        }

        _ = count;
    }

    public static void NotifyUnloadedThing(Thing thing)
    {
        if (thing == null)
            return;

        int pawnId;
        Pawn pawn = null;
        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;
        lock (LockObj)
        {
            if (!PawnIdByThingId.TryGetValue(thing.thingIDNumber, out pawnId))
                return;

            // 清理过期缓存
            if (now >= 0 &&
                RecentlyUnloadedPawnUntilTickById.TryGetValue(pawnId, out var until) &&
                now > until)
            {
                RecentlyUnloadedPawnUntilTickById.Remove(pawnId);
                RecentlyUnloadedPawnById.Remove(pawnId);
            }

            // 如果该 pawn 刚刚被卸下且仍然有效，直接归还（避免全图扫描）
            if (RecentlyUnloadedPawnById.TryGetValue(pawnId, out pawn) &&
                pawn != null &&
                pawn.Spawned &&
                !pawn.Dead)
            {
                // 直接归还，不入 pending
            }
            else
            {
                pawn = null;
                if (!PendingByPawnId.TryGetValue(pawnId, out var list))
                {
                    list = new List<Thing>();
                    PendingByPawnId[pawnId] = list;
                }

                // 避免重复加入
                if (!list.Contains(thing))
                    list.Add(thing);
            }
        }

        if (pawn != null)
        {
            TryGiveBack(pawn, thing);
        }
    }

    public static void NotifyUnloadedPawn(Pawn pawn)
    {
        if (pawn == null)
            return;

        var tm = Find.TickManager;
        var now = tm == null ? -1 : tm.TicksGame;

        List<Thing> list;
        lock (LockObj)
        {
            // 记录“最近卸下的 pawn”，以便后续卸货时快速归还（避免扫描地图）
            RecentlyUnloadedPawnById[pawn.thingIDNumber] = pawn;
            if (now >= 0)
                RecentlyUnloadedPawnUntilTickById[pawn.thingIDNumber] = now + 600; // 10 秒左右缓存

            if (!PendingByPawnId.TryGetValue(pawn.thingIDNumber, out list) || list == null || list.Count == 0)
                return;
            PendingByPawnId.Remove(pawn.thingIDNumber);
        }

        for (var i = 0; i < list.Count; i++)
            TryGiveBack(pawn, list[i]);
    }

    private static IEnumerable<Thing> EnumeratePersonalThings(Pawn pawn)
    {
        // 1) 原版背包
        var inv = pawn.inventory?.innerContainer;
        if (inv != null)
        {
            for (var i = 0; i < inv.Count; i++)
                yield return inv[i];
        }

        // 2) 装备/穿戴（有些 mod 可能把“捡起”实现为伪装备）
        var eq = pawn.equipment?.AllEquipmentListForReading;
        if (eq != null)
        {
            for (var i = 0; i < eq.Count; i++)
                yield return eq[i];
        }

        var ap = pawn.apparel?.WornApparel;
        if (ap != null)
        {
            for (var i = 0; i < ap.Count; i++)
                yield return ap[i];
        }

        // 2) 通过反射抓“其它容器”（例如 PickUpAtHome 可能用自定义 ThingOwner 存放）
        // 仅在调试/功能开启时调用，成本可接受。
        foreach (var t in EnumerateThingOwnersViaReflectionDeep(pawn))
            yield return t;
    }

    private static IEnumerable<Thing> EnumerateThingOwnersViaReflectionDeep(Pawn pawn)
    {
        if (pawn is not ThingWithComps twc)
            yield break;

        // 扫 pawn / comps / tracker 子对象的字段，找 ThingOwner。
        foreach (var holder in EnumerateObjectsToScanDeep(twc))
        {
            if (holder == null) continue;
            var type = holder.GetType();
            var fields = GetThingOwnerFieldsCached(type);
            for (var i = 0; i < fields.Length; i++)
            {
                var f = fields[i];
                if (f == null) continue;
                if (f.GetValue(holder) is not ThingOwner owner)
                    continue;

                for (var j = 0; j < owner.Count; j++)
                    yield return owner[j];
            }
        }
    }

    private static FieldInfo[] GetThingOwnerFieldsCached(Type type)
    {
        lock (LockObj)
        {
            if (ThingOwnerFieldsByType.TryGetValue(type, out var cached) && cached != null)
                return cached;

            var all = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (all == null || all.Length == 0)
            {
                cached = Array.Empty<FieldInfo>();
                ThingOwnerFieldsByType[type] = cached;
                return cached;
            }

            var list = new List<FieldInfo>();
            for (var i = 0; i < all.Length; i++)
            {
                var f = all[i];
                if (f == null) continue;
                if (typeof(ThingOwner).IsAssignableFrom(f.FieldType))
                    list.Add(f);
            }

            cached = list.Count == 0 ? Array.Empty<FieldInfo>() : list.ToArray();
            ThingOwnerFieldsByType[type] = cached;
            return cached;
        }
    }

    private static IEnumerable<object> EnumerateObjectsToScanDeep(ThingWithComps pawn)
    {
        yield return pawn;

        // Pawn 常见 tracker
        if (pawn is Pawn p)
        {
            if (p.inventory != null) yield return p.inventory;
            if (p.equipment != null) yield return p.equipment;
            if (p.apparel != null) yield return p.apparel;
            if (p.carryTracker != null) yield return p.carryTracker;
        }

        var comps = pawn.AllComps;
        if (comps == null) yield break;
        for (var i = 0; i < comps.Count; i++)
        {
            var c = comps[i];
            if (c != null) yield return c;
        }
    }

    private static void TryGiveBack(Pawn pawn, Thing thing)
    {
        if (pawn == null || thing == null)
            return;

        try
        {
            // 若仍在地图容器中，先移除再塞回去
            if (thing.Spawned)
                thing.DeSpawn();

            // 优先继续手持（如果现在空手）
            if (pawn.carryTracker != null && pawn.carryTracker.CarriedThing == null && pawn.carryTracker.TryStartCarry(thing))
                return;

            // 其次进背包
            var inv = pawn.inventory?.innerContainer;
            if (inv != null && inv.TryAddOrTransfer(thing, canMergeWithExistingStacks: true))
                return;

            // 兜底：放脚下
            if (pawn.Spawned && pawn.Map != null)
                GenPlace.TryPlaceThing(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near);
        }
        catch (Exception e)
        {
            Log.Warning($"[ShuttleNoAutoDisembark] Give back personal cargo failed: {e}");
        }
    }

    private static string BuildSignature(Thing thing)
    {
        try
        {
            if (thing?.def == null)
                return null;

            var defName = thing.def.defName ?? "null";
            var stuff = thing.Stuff?.defName ?? "null";
            var hp = thing.HitPoints;
            var stack = thing.stackCount;

            var qc = thing.TryGetComp<CompQuality>();
            var quality = qc == null ? "none" : qc.Quality.ToString();

            // def+stuff+hp+quality+stack as a pragmatic signature
            return $"{defName}|{stuff}|hp={hp}|q={quality}|stack={stack}";
        }
        catch
        {
            return null;
        }
    }

    // 不再做全图扫描找 Pawn（会导致原版卸货时明显卡顿）
}

