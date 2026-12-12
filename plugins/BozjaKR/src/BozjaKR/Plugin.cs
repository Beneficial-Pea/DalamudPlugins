using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Game.Command;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Objects.Enums;
using FateState = Dalamud.Game.ClientState.Fates.FateState;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using Lumina.Excel.Sheets;
using System.Numerics;
using Obj = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows7.0")]
namespace BozjaKR;

public unsafe class Plugin : IDalamudPlugin
{
    readonly IDalamudPluginInterface api;
    readonly IFramework framework;
    readonly ICommandManager cmds;
    readonly IObjectTable objects;
    readonly ITargetManager targets;
    readonly IClientState client;
    readonly ICondition cond;
    readonly IFateTable fates;
    readonly IGameGui gui;
    readonly IDataManager data;
    readonly Services services;
    readonly Travel travel;
    readonly Recruitment ce;
    readonly Rotation rotation;
    bool open, run, home, away, returning;
    uint map;
    Rules.Pad? pad;
    ushort selected;
    readonly Options settings;
    readonly Chase chase = new();
    readonly ReturnBudget transfers = new();
    readonly Selection selection = new();
    long mountWait, nextDismount, emptySince;
    bool triedMount;
    long dismountStarted;
    int blockId;
    float radius => settings.Radius;

    long next, ceLast, travelWait, confirmUntil;
    string state = "지역을 선택하면 시작합니다.";
    public Plugin(IDalamudPluginInterface api, IFramework framework, ICommandManager cmds,
        IObjectTable objects, ITargetManager targets, IClientState client, ICondition cond,
        IFateTable fates, IGameGui gui, IDataManager data)
    {
        this.api = api; this.framework = framework; this.cmds = cmds; this.objects = objects; this.targets = targets;
        this.client = client; this.cond = cond; this.fates = fates; this.gui = gui; this.data = data;
        settings = api.GetPluginConfig() as Options ?? new();
        services = new(api); travel = new(services); ce = new(gui);
        rotation = new(services.SetRotation);
        cmds.AddHandler("/bzkr", new CommandInfo((_, a) => { if (a == "stop") Stop(); else open = !open; }) { HelpMessage = "보즈야 설정 열기 · /bzkr stop 중지" });
        api.UiBuilder.Draw += Draw;
        api.UiBuilder.OpenConfigUi += Show;
        framework.Update += Tick;
    }
    void Show() => open = true;
    bool Check()
    {
        try
        {
            var missing = services.Check(radius > 0);
            state = missing.Length == 0 ? "연동 확인 · RSR, vnavmesh, Lifestream" : "연동 누락 · " + missing;
            return missing.Length == 0;
        }
        catch (Exception e) { state = "연동 점검 실패 · " + e.Message; return false; }
    }
    void Stop()
    {
        run = false; selected = 0; ceLast = travelWait = confirmUntil = 0; returning = away = home = false; ce.Reset();
        chase.Reset(); transfers.Reset(); dismountStarted = mountWait = emptySince = 0; triedMount = false;
        state = "중지";
        try { travel.Stop(); } catch (Exception e) { state = e.Message; }
        try { rotation.Set(Mode.Off); } catch (Exception e) { state = e.Message; }
    }
    public void Dispose()
    {
        framework.Update -= Tick;
        api.UiBuilder.Draw -= Draw;
        api.UiBuilder.OpenConfigUi -= Show;
        cmds.RemoveHandler("/bzkr"); Stop();
    }
    void Draw()
    {
        if (!open) return;
        if (ImGui.Begin("보즈야 전선 도우미  ·  KR 0.3", ref open, ImGuiWindowFlags.AlwaysAutoResize))
        {
            var zone = client.TerritoryType;
            ImGui.TextUnformatted(zone switch { 920 => "보즈야 남부전선", 975 => "자트노르 고원", _ => "보즈야 또는 자트노르에서 사용하세요." });
            foreach (var p in Rules.Pads(zone).Where(p => p.Area > 0))
            {
                var label = data.GetExcelSheet<PlaceName>().GetRow(p.Name).Name.ToString();
                if (ImGui.Button($"{p.Area}구역   {label}##{p.Name}") && (!run || pad != p))
                {
                    Stop(); if (!Check()) continue; pad = p; map = zone; run = home = true; state = "이동 준비";
                }
            }
            bool changed = ImGui.SliderFloat("우회 반경 (m)", ref settings.Radius, 0, 30);
            changed |= ImGui.Checkbox("장거리 자동 탑승", ref settings.Mount);
            changed |= ImGui.Checkbox("긴급 교전 신청 및 입장", ref settings.Ce);
            if (ImGui.CollapsingHeader("돌발 선택 및 제외 목록"))
            {
                changed |= ImGui.SliderInt("최대 진행률 (%)", ref settings.Limit, 0, 100);
                changed |= ImGui.SliderInt("최소 남은 시간 (초)", ref settings.MinTime, 0, 300);
                ImGui.InputInt("제외할 돌발 ID", ref blockId);
                if (ImGui.Button("제외 목록 추가") && (Sector.Fate(920, blockId) > 0 || Sector.Fate(975, blockId) > 0))
                    changed |= settings.Blocked.Add((ushort)blockId);
                if (selected != 0 && ImGui.Button("현재 돌발 제외")) changed |= settings.Blocked.Add(selected);
                foreach (var id in settings.Blocked.ToArray())
                    if (ImGui.SmallButton($"{id} 제외 해제")) changed |= settings.Blocked.Remove(id);
            }
            if (changed) api.SavePluginConfig(settings);
            ImGui.Separator();
            ImGui.TextUnformatted($"{(run ? pad?.Area + "구역" : "대기")}  ·  RSR {rotation.Active}");
            ImGui.TextUnformatted(travel.Loading ? "이동 지도 로딩 대기" : state);
            if (!run && ImGui.Button("연동 점검")) Check();
            if (run) ImGui.TextUnformatted($"경로 적용 {travel.Moves}회 · 정체 복구 {travel.Recoveries}회");
            if (run) ImGui.TextUnformatted($"돌발 ID {selected}  ·  RSR 명령 {rotation.Commands}회");
            ImGui.TextUnformatted(ce.Info);
            if (ImGui.Button("중지  /bzkr stop")) Stop();
        }
        ImGui.End();
    }
    void Tick(IFramework _)
    {
        if (!run) return;
        try
        {
            long now = Environment.TickCount64;
            if (!client.IsLoggedIn || client.TerritoryType != map) { Stop(); return; }
            var me = objects.LocalPlayer;
            if (me == null || cond[ConditionFlag.BetweenAreas] || cond[ConditionFlag.BetweenAreas51])
            {
                travel.Stop();
                return;
            }
            if (me.IsDead) { dismountStarted = emptySince = 0; travel.Stop(); rotation.Set(Mode.Off); state = "부활 대기"; return; }
            if (now < next) return;
            next = now + 100;
            var pos = me.Position;
            if (!cond[ConditionFlag.Mounted]) dismountStarted = 0;
            var container = DynamicEventContainer.GetInstance();
            var current = container == null ? null : container->GetCurrentEvent();
            if (current != null && Rules.Regular(map, current->DynamicEventId) &&
                current->State is DynamicEventState.Warmup or DynamicEventState.Battle)
            {
                if (ceLast == 0) { emptySince = 0; ce.Reset(); transfers.Reset(); chase.Reset(); mountWait = travelWait = confirmUntil = 0; returning = false; triedMount = false; }
                travel.Stop(); selected = 0; ceLast = now;
                away = Sector.Ce(map, current->DynamicEventId) != pad!.Area;
                home = false;
                state = "긴급 교전 · " + current->Name.ToString();
                rotation.Set(Mode.Auto); return;
            }
            if (ceLast != 0)
            {
                rotation.Set(Mode.Off);
                if (now - ceLast < 2500) return;
                ceLast = 0; home = away; travelWait = 0;
            }
            if (!settings.Ce && ce.Info.Length > 0) ce.Reset();
            if (settings.Ce && ce.Poll(map, now))
            {
                travel.Stop();
                if (rotation.Active == Mode.Henched) targets.Target = null;
                state = "긴급 교전 입장 대기"; return;
            }
            if (home)
            {
                if (ce.Imminent) { travel.Stop(); state = "교전 입장 대기"; return; }
                ReturnHome(pos, now); return;
            }
            Field(pos, now);
        }
        catch (Exception e) { Stop(); state = "중단 · " + e.Message; open = true; }
    }
    void ReturnHome(Vector3 pos, long now)
    {
        if (Rules.Arrived(pad!, pos)) { returning = home = away = false; travel.Stop(); travelWait = confirmUntil = 0; return; }
        if (cond[ConditionFlag.InCombat]) { travel.Stop(); state = "전투 종료 대기"; return; }
        if (!transfers.Allow(now) && now >= travelWait) { Stop(); state = "복귀 실패 · 에테라이트 해금 및 데존 확인"; open = true; return; }
        if (Dismount(now)) return;
        if (now < confirmUntil && Recruitment.Confirm(gui, s => !s.Contains("취소") && (s.Contains("데존") || s.Contains("귀환하시겠") || s.Contains("귀환하겠")))) confirmUntil = 0;
        bool atBase = Rules.AtBase(map, pos);
        if (atBase)
        {
            away = false;
            if (returning) { travelWait = confirmUntil = 0; returning = false; }
        }
        if (now < travelWait) return;
        var stone = objects.Where(o => o.BaseId == 2011160 && o.IsTargetable).MinBy(o => Vector3.Distance(pos, o.Position));
        if (!away && stone != null && Vector3.Distance(pos, stone.Position) < 65)
        {
            state = "에테라이트 접근";
            if (Vector3.Distance(pos, stone.Position) > 4)
            {
                var delta = pos - stone.Position; delta.Y = 0; if (delta.LengthSquared() < 0.01f) { travel.Stop(); return; }
                if (!travel.Go(pos, stone.Position + Vector3.Normalize(delta) * 2.4f, [], 0, now))
                { Stop(); state = "에테라이트 접근 실패"; open = true; }
                return;
            }
            travel.Stop();
            if (services.Teleport(pad!.Name)) { transfers.Sent(); travelWait = now + 12000; state = "선택 구역 전송 대기"; }
            else travelWait = now + 1000;
            return;
        }
        travel.Stop();
        if (atBase) { state = "거점 에테라이트 로딩 대기"; return; }
        var am = ActionManager.Instance();
        state = "데존 대기";
        var existing = gui.GetAddonByName<FFXIVClientStructs.FFXIV.Client.UI.AddonSelectYesno>("SelectYesno");
        if (existing != null && existing->IsVisible) return;
        if (am != null && am->GetActionStatus(ActionType.GeneralAction, 8) == 0 && am->UseAction(ActionType.GeneralAction, 8))
        { transfers.Sent(); returning = true; confirmUntil = now + 5000; travelWait = now + 12000; state = "데존 시전"; }
    }
    static ushort MobId(IBattleNpc m) => ((Obj*)m.Address)->FateId;
    bool Dismount(long now, bool rolling = false)
    {
        if (!cond[ConditionFlag.Mounted]) { dismountStarted = 0; return false; }
        if (dismountStarted == 0) dismountStarted = now;
        if (now - dismountStarted > 8000) { Stop(); state = "하차 실패 · 직접 하차 후 다시 시작하세요."; open = true; return true; }
        if (!rolling) travel.Stop();
        if (now >= nextDismount)
        {
            nextDismount = now + 1200;
            var am = ActionManager.Instance();
            if (am != null) am->UseAction(ActionType.GeneralAction, 23);
        }
        state = "하차 대기";
        return true;
    }

    void LeaveField(long now, bool defer)
    {
        if (defer && selected != 0) selection.Defer(selected, now);
        if (rotation.Active == Mode.Henched)
        {
            targets.Target = null;
            rotation.Set(Mode.Off);
        }
        travel.Stop(); selected = 0; triedMount = false; mountWait = emptySince = 0; chase.Reset();
        state = defer ? "접근 실패 · 60초간 제외" : "돌발 대기";
    }
    void Field(Vector3 pos, long now)
    {
        var manager = FateManager.Instance();
        ushort local = manager == null ? (ushort)0 : manager->GetCurrentFateId();
        var list = fates.Where(f => Sector.Fate(map, f.FateId) == pad!.Area && f.Position != Vector3.Zero &&
            float.IsFinite(f.Position.LengthSquared()) && !settings.Blocked.Contains(f.FateId)).ToList();
        if (selected != 0 && settings.Blocked.Contains(selected)) { LeaveField(now, false); return; }
        if (selected == 0)
        {
            selected = selection.Pick(list.Where(f => f.State == FateState.Running && f.Progress < 100)
                .Select(f => new Candidate(f.FateId, Vector3.Distance(pos, f.Position), f.Progress, (int)f.TimeRemaining)),
                local, settings.Limit, settings.MinTime, now);
            if (selected == 0) { travel.Stop(); state = "돌발 대기"; return; }
        }
        var fate = list.FirstOrDefault(f => f.FateId == selected);
        bool complete = fate != null && (fate.Progress >= 100 || fate.State is FateState.Ended or FateState.Failed);
        bool inside = fate != null && local == selected && fate.State == FateState.Running &&
            Vector2.Distance(new(pos.X, pos.Z), new(fate.Position.X, fate.Position.Z)) <= fate.Radius + 2;
        if (complete) { LeaveField(now, false); return; }
        if (rotation.Active == Mode.Henched)
        {
            if (!inside) targets.Target = null;
            if (!rotation.Track(inside, fate != null, complete, now)) { LeaveField(now, false); return; }
            if (!inside)
            {
                travel.Stop(); state = "돌발 재인식 대기"; return;
            }
        }
        if (fate == null || fate.State != FateState.Running) { LeaveField(now, false); return; }
        float distance = Vector3.Distance(pos, fate.Position);
        if ((inside || distance < Math.Max(8, fate.Radius + 3)) && Dismount(now, !inside && distance > 5)) return;
        if (!inside && !triedMount && settings.Mount && distance > Math.Max(65, fate.Radius + 20) &&
            !cond[ConditionFlag.InCombat] && !cond[ConditionFlag.Mounted] && !ce.Imminent)
        {
            triedMount = true;
            var am = ActionManager.Instance();
            if (am != null && am->GetActionStatus(ActionType.GeneralAction, 9) == 0 && am->UseAction(ActionType.GeneralAction, 9))
            { mountWait = now + 3000; state = "탑승 대기"; return; }
        }
        if (!inside && !cond[ConditionFlag.Mounted] && now < mountWait && !cond[ConditionFlag.InCombat]) return;
        var mobs = objects.OfType<IBattleNpc>().Where(o => o.BattleNpcKind == BattleNpcSubKind.Combatant &&
            !o.IsDead && o.IsTargetable && o.StatusFlags.HasFlag(StatusFlags.Hostile) &&
            (o.StatusFlags & (StatusFlags.PartyMember | StatusFlags.AllianceMember)) == 0).ToList();
        List<Threat> Threats() => radius <= 0 ? [] : mobs.Where(m => MobId(m) == 0 &&
            !m.StatusFlags.HasFlag(StatusFlags.InCombat) && Vector3.DistanceSquared(m.Position, pos) < 4225)
            .Select(m => new Threat(m.Position, Threat.Classify(m.BaseId), m.Rotation)).ToList();
        if (inside)
        {
            var aim = mobs.Where(m => Rules.Target(selected, local, MobId(m)) &&
                Vector3.Distance(m.Position, fate.Position) <= fate.Radius + 3)
                .OrderByDescending(m => m.GameObjectId == targets.Target?.GameObjectId)
                .ThenBy(m => Vector3.Distance(pos, m.Position)).FirstOrDefault();
            if (targets.Target?.GameObjectId != aim?.GameObjectId) targets.Target = aim;
            rotation.Field(true, now);
            state = aim == null ? "돌발 대상 대기" : aim.Name.TextValue;
            if (aim == null)
            {
                chase.Reset(); travel.Stop();
                if (emptySince == 0) emptySince = now;
                if (now - emptySince > 45000 && !cond[ConditionFlag.InCombat]) LeaveField(now, true);
                return;
            }
            emptySince = 0;
            if (chase.Follow(aim.GameObjectId, Vector3.Distance(pos, aim.Position) - aim.HitboxRadius))
            {
                if (!travel.Go(pos, aim.Position, Threats(), radius, now)) LeaveField(now, true);
            }
            else travel.Stop();
            return;
        }
        state = "이동 · " + fate.Name.TextValue;
        if (distance < 3)
        {
            travel.Stop();
            if (emptySince == 0) emptySince = now;
            if (now - emptySince > 12000) LeaveField(now, true);
            return;
        }
        emptySince = 0;
        if (!travel.Go(pos, fate.Position, Threats(), radius, now)) LeaveField(now, true);
    }
}
