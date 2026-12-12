using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using System.Numerics;
using Obj = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
namespace BozjaKR;

public unsafe partial class Plugin
{
    readonly FarmWindow farmWindow = new();
    ushort farming;
    ulong farmTarget, unreachable;
    long retryFarm, avoidUntil;
    readonly Dictionary<ushort, FarmSpot> observed = [];
    long nextScan;
    ushort focus;
    void ObserveFarm(SummonChain chain, Vector3 pos, long now)
    {
        if (now < nextScan || settings.FarmSpots.ContainsKey(chain.Ce) || observed.ContainsKey(chain.Ce)) return;
        nextScan = now + 1500;
        var seen = Hostiles().Where(m => m.NameId == chain.Enemy && MobId(m) == 0)
            .MinBy(m => Arrival.Horizontal(pos, m.Position));
        if (seen != null) observed[chain.Ce] = FarmSpot.At(seen.Position);
    }
    string EnemyName(SummonChain row)
        => data.GetExcelSheet<Lumina.Excel.Sheets.BNpcName>().GetRowOrDefault(row.Enemy)?.Singular.ToString() ?? $"#{row.Enemy}";
    static bool ChainOpen(SummonChain chain)
    {
        var events = DynamicEventContainer.GetInstance();
        if (events != null)
            foreach (ref var e in events->Events)
                if (chain.LinkedCe(e.DynamicEventId) && e.State is DynamicEventState.Register or DynamicEventState.Warmup or DynamicEventState.Battle)
                    return true;
        return false;
    }
    void EndFarm()
    {
        if (farming == 0) return;
        travel.Stop(); chase.Reset(); approach.Reset();
        if (farmTarget != 0 && targets.Target?.GameObjectId == farmTarget) targets.Target = null;
        if (rotation.InField) rotation.Set(Mode.Off);
        farming = 0; farmTarget = unreachable = 0;
        mount.Reset(); retryFarm = avoidUntil = 0;
    }
    void Farm(SummonChain chain, Vector3 pos, long now)
    {
        if (farming != chain.Ce)
        {
            EndFarm(); travel.Stop(); movingAhead = 0;
            farming = chain.Ce; mount.Reset();
        }
        if (now < retryFarm) { state = "사냥 지점 경로 재탐색 대기"; return; }
        var player = objects.LocalPlayer!;
        var mobs = Hostiles();
        string name = EnemyName(chain);
        var spot = settings.FarmSpots.GetValueOrDefault(chain.Ce) ?? observed.GetValueOrDefault(chain.Ce);
        bool combat = cond[ConditionFlag.InCombat];
        var aim = mobs.Where(m =>
            chain.Eligible(m.NameId, MobId(m), m.StatusFlags.HasFlag(StatusFlags.InCombat),
                m.TargetObjectId == player.GameObjectId || (combat && m.GameObjectId == farmTarget)) &&
            (m.GameObjectId != unreachable || now >= avoidUntil) &&
            (spot == null || spot.Contains(m.Position)) &&
            Arrival.Horizontal(pos, m.Position) <= 85 &&
            ActionManager.CanUseActionOnTarget(142, (Obj*)m.Address))
            .OrderByDescending(m => m.TargetObjectId == player.GameObjectId)
            .ThenByDescending(m => m.GameObjectId == farmTarget)
            .ThenBy(m => Arrival.Horizontal(pos, m.Position)).FirstOrDefault();
        if (aim == null)
        {
            if (farmTarget != 0)
            {
                if (targets.Target?.GameObjectId == farmTarget) targets.Target = null;
                travel.Stop(); chase.Reset(); farmTarget = 0; mount.Reset();
            }
            rotation.Set(Mode.Off);
            var point = spot?.Point();
            if (!combat && point is Vector3 p && Arrival.Horizontal(pos, p) > 12)
            {
                float distance = Arrival.Horizontal(pos, p);
                if (MountForTrip(distance, now)) return;
                state = "사냥 지점 이동 · " + name;
                if (!travel.Go(pos, p, Threats(mobs, pos, now), radius, now)) retryFarm = now + 10000;
            }
            else
            {
                travel.Stop();
                state = point == null ? $"주변에 {name} 없음 · 사냥 지점 지정 가능" : $"재등장 대기 · {name}";
            }
            return;
        }
        if (spot == null) observed[chain.Ce] = FarmSpot.At(aim.Position);
        if (farmTarget != aim.GameObjectId)
        {
            travel.Stop(); chase.Reset();
            if (targets.Target?.GameObjectId == farmTarget) targets.Target = null;
            if (farmTarget != 0) mount.Reset();
            farmTarget = aim.GameObjectId;
        }
        float gap = Arrival.Horizontal(pos, aim.Position) - aim.HitboxRadius;
        if (cond[ConditionFlag.Mounted] && gap < 14 && Dismount(now)) return;
        var threats = Threats(mobs, pos, now, farmTarget, engaging: true);
        var route = PullRoute.Choose(pos, aim.Position, aim.HitboxRadius, aim.Position, 20, threats, radius);
        if (route.Risk == 3 && gap > 2.9f && !combat)
        {
            travel.Stop(); rotation.Set(Mode.Off); unreachable = farmTarget; avoidUntil = now + 6000;
            state = "일반 몹과 겹친 대상 건너뛰기"; return;
        }
        if (!combat && gap >= 20) rotation.Set(Mode.Off);
        if (!combat && MountForTrip(gap, now)) return;
        if (targets.SoftTarget is { } soft && soft.GameObjectId != farmTarget) targets.SoftTarget = null;
        if (targets.Target?.GameObjectId != farmTarget) targets.Target = aim;
        if (targets.Target?.GameObjectId != farmTarget) { rotation.Set(Mode.Off); travel.Stop(); return; }
        // Keep a single explicit target, including when skirmish mode is Henched.
        bool canPull = gap <= 2.9f || combat || route.Risk == 0;
        rotation.Set(!cond[ConditionFlag.Mounted] && canPull ? Mode.Manual : Mode.Off);
        if (combat) defense.Update(settings.Defense, true, player.CurrentHp, player.MaxHp, settings.DefenseHp, now, services.RequestDefense);
        state = $"소환 몹 사냥 · {name}";
        if (route.Risk < 3 && chase.Follow(farmTarget, gap))
        {
            if (!travel.Go(pos, route.Point, threats, radius, now, strict: true))
            {
                unreachable = farmTarget; avoidUntil = now + 10000;
                rotation.Set(Mode.Off);
            }
        }
        else travel.Stop();
    }
}
