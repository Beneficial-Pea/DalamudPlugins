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
    ulong farmTarget;
    readonly Dictionary<ulong,long> avoidUntil = [];
    long retryFarm;
    SummonChain? activeFarm;
    readonly FarmCircuit circuit = new();
    readonly EntryPlan farmEntry = new();
    void ChangePack(long now)
    {
        travel.Stop(); chase.Reset(); mount.Reset(); farmEntry.Reset();
        circuit.Next(); avoidUntil.Clear(); retryFarm = now + 1200;
        state = "다음 밀집지 탐색";
    }
    readonly Dictionary<uint, string> enemyNames = [];
    string EnemyName(SummonChain row)
    {
        if (enemyNames.TryGetValue(row.Enemy, out var name)) return name;
        name = data.GetExcelSheet<Lumina.Excel.Sheets.BNpcName>().GetRowOrDefault(row.Enemy)?.Singular.ToString();
        return string.IsNullOrEmpty(name) ? $"#{row.Enemy}" : enemyNames[row.Enemy] = name;
    }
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
        farming = 0; farmTarget = 0; avoidUntil.Clear();
        mount.Reset(); farmEntry.Reset(); circuit.Found(); retryFarm = 0;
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
        bool pinned = settings.FarmSpots.TryGetValue(chain.Ce, out var spot);
        bool combat = cond[ConditionFlag.InCombat];
        if (!pinned)
        {
            var pack = circuit.Choose(chain, pos);
            if (!circuit.Observed.HasValue)
                circuit.Observe(mobs.Where(m => chain.Eligible(m.NameId, MobId(m),
                    m.StatusFlags.HasFlag(StatusFlags.InCombat), m.TargetObjectId == player.GameObjectId))
                    .Select(m => m.Position).ToList(), pos);
            if (circuit.Observed == null && circuit.Ground == null)
            {
                if (!services.Ready) { travel.Stop(); state = "밀집지 이동 경로 준비 중"; return; }
                if (!circuit.Project(services.FarmGround(pack.World(pos.Y))))
                {
                    ChangePack(now);
                    state = "밀집지 지형 확인 실패 · 다음 지점 탐색";
                    return;
                }
            }
            spot = FarmSpot.At((circuit.Observed ?? circuit.Ground)!.Value);
        }
        var aim = mobs.Where(m =>
            chain.Eligible(m.NameId, MobId(m), m.StatusFlags.HasFlag(StatusFlags.InCombat),
                m.TargetObjectId == player.GameObjectId || (combat && m.GameObjectId == farmTarget)) &&
            (combat || now >= avoidUntil.GetValueOrDefault(m.GameObjectId)) &&
            (spot!.Contains(m.Position) || (combat && m.GameObjectId == farmTarget)) &&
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
            if (combat) { travel.Stop(); circuit.Found(); state = "전투 종료 대기"; return; }
            var point = spot!.Point();
            float distance = Arrival.Horizontal(pos, point);
            var guards = Threats(mobs, pos, now);
            bool nearby = distance <= 12 || (!pinned && distance <= 50 && farmEntry.AtAlternate(pos));
            if (!pinned && circuit.Empty(nearby, now)) { ChangePack(now); return; }
            if (nearby)
            {
                travel.Stop();
                state = pinned ? $"재등장 대기 · {name}" : $"밀집지 확인 중 · {name}";
                return;
            }
            if (!pinned && !farmEntry.TrySafeGoal(pos, point, 48, guards, radius, out point))
            { ChangePack(now); return; }
            if (MountForTrip(Arrival.Horizontal(pos, point), now)) return;
            state = (pinned ? "저장 지점 이동 · " : "밀집지 이동 · ") + name;
            if (!travel.Go(pos, point, guards, radius, now, strict: distance <= 70))
            {
                if (pinned) retryFarm = now + 10000;
                else ChangePack(now);
            }
            return;
        }
        if (combat) circuit.Engaged(); else circuit.Found();
        farmEntry.Reset();
        if (farmTarget != aim.GameObjectId)
        {
            travel.Stop(); chase.Reset();
            if (targets.Target?.GameObjectId == farmTarget) targets.Target = null;
            if (farmTarget != 0) mount.Reset();
            farmTarget = aim.GameObjectId;
        }
        float gap = Arrival.Horizontal(pos, aim.Position) - aim.HitboxRadius;
        var threats = Threats(mobs, pos, now, farmTarget, engaging: true);
        var route = PullRoute.Choose(pos, aim.Position, aim.HitboxRadius, aim.Position, 20, threats, radius);
        if (route.Risk == 3 && gap > 2.9f && !combat)
        {
            travel.Stop(); rotation.Set(Mode.Off); avoidUntil[farmTarget] = now + 15000;
            state = "일반 몹과 겹친 대상 건너뛰기"; return;
        }
        if (cond[ConditionFlag.Mounted] && gap < 14 && Dismount(now)) return;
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
                avoidUntil[farmTarget] = now + 15000;
                rotation.Set(Mode.Off);
            }
        }
        else travel.Stop();
    }
}
