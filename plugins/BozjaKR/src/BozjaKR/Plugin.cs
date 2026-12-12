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

public unsafe partial class Plugin : IDalamudPlugin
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
    readonly Presets presets;
    readonly Dodge dodge;
    readonly Defense defense = new();
    bool run, home, away, returning;
    uint map;
    Rules.Pad? pad;
    ushort selected;
    readonly Options settings;
    readonly Chase chase = new();
    readonly Approach approach = new();
    readonly ReturnBudget transfers = new();
    readonly Selection selection = new();
    long mountWait, nextDismount, emptySince;
    bool triedMount;
    long dismountStarted;

    float radius => settings.Radius;

    long next, ceLast, travelWait, confirmUntil;
    string state = "지역을 선택하면 시작합니다.";
    public Plugin(IDalamudPluginInterface api, IFramework framework, ICommandManager cmds,
        IObjectTable objects, ITargetManager targets, IClientState client, ICondition cond,
        IFateTable fates, IGameGui gui, IDataManager data, ITextureProvider textures)
    {
        this.api = api; this.framework = framework; this.cmds = cmds; this.objects = objects; this.targets = targets;
        this.client = client; this.cond = cond; this.fates = fates; this.gui = gui; this.data = data;
        settings = api.GetPluginConfig() as Options ?? new();
        services = new(api); travel = new(services); ce = new(gui);
        rotation = new(services.SetRotation) { Manual = settings.Manual };
        presets = new(api); dodge = new(presets);
        this.textures = textures;
        mainWindow = new(this, false);
        configWindow = new(this, true);
        windows.AddWindow(mainWindow);
        windows.AddWindow(configWindow);
        cmds.AddHandler("/bzkr", new CommandInfo((_, arg) => Command(arg)) { HelpMessage = "메인 창 · /bzkr config 설정 · /bzkr stop 중지" });
        api.UiBuilder.Draw += Draw;
        api.UiBuilder.OpenMainUi += Show;
        api.UiBuilder.OpenConfigUi += ShowConfig;
        framework.Update += Tick;
    }
    void Show() => mainWindow.IsOpen = true;
    void ShowConfig() => OpenPage(pageId);
    void Command(string arg)
    {
        switch (arg.Trim().ToLowerInvariant())
        {
            case "stop": Stop(); break;
            case "config": case "settings": ShowConfig(); break;
            default: mainWindow.Toggle(); break;
        }
    }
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
        dodge.Release();
        run = false; selected = 0; ceLast = travelWait = confirmUntil = 0; returning = away = home = false; ce.Reset();
        chase.Reset(); approach.Reset(); transfers.Reset(); dismountStarted = mountWait = emptySince = 0; triedMount = false;
        state = "중지";
        try { travel.Stop(); } catch (Exception e) { state = e.Message; }
        try { rotation.Set(Mode.Off); } catch (Exception e) { state = e.Message; }
    }
    public void Dispose()
    {
        framework.Update -= Tick;
        api.UiBuilder.Draw -= Draw;
        api.UiBuilder.OpenConfigUi -= ShowConfig;
        api.UiBuilder.OpenMainUi -= Show;
        windows.RemoveAllWindows();
        SaveChanges();
        cmds.RemoveHandler("/bzkr"); Stop();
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
                travel.Stop(); dodge.Release();
                return;
            }
            if (me.IsDead) { approach.Reset(); dodge.Release(); dismountStarted = emptySince = 0; travel.Stop(); rotation.Set(Mode.Off); state = "부활 대기"; return; }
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
                dodge.Release(); rotation.Set(Mode.Auto); return;
            }
            if (ceLast != 0)
            {
                rotation.Set(Mode.Off);
                if (now - ceLast < 2500) return;
                ceLast = 0; home = away; travelWait = 0;
            }
            if (!settings.Ce && ce.Info.Length > 0) ce.Reset();
            if (settings.Ce && ce.Poll(map, now, settings.BlockedCes))
            {
                travel.Stop();
                dodge.Release(); if (rotation.InField) targets.Target = null;
                state = "긴급 교전 입장 대기"; return;
            }
            if (home)
            {
                if (ce.Imminent) { travel.Stop(); state = "교전 입장 대기"; return; }
                ReturnHome(pos, now); return;
            }
            Field(pos, now);
        }
        catch (Exception e) { Stop(); state = "중단 · " + e.Message; Show(); }
    }
    void ReturnHome(Vector3 pos, long now)
    {
        if (Rules.Arrived(pad!, pos)) { returning = home = away = false; travel.Stop(); travelWait = confirmUntil = 0; return; }
        if (cond[ConditionFlag.InCombat]) { travel.Stop(); state = "전투 종료 대기"; return; }
        if (!transfers.Allow(now) && now >= travelWait) { Stop(); state = "복귀 실패 · 에테라이트 해금 및 데존 확인"; Show(); return; }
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
                { Stop(); state = "에테라이트 접근 실패"; Show(); }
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
        if (now - dismountStarted > 8000) { Stop(); state = "하차 실패 · 직접 하차 후 다시 시작하세요."; Show(); return true; }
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
        dodge.Release();
        if (defer && selected != 0) selection.Defer(selected, now);
        if (rotation.InField)
        {
            targets.Target = null;
            rotation.Set(Mode.Off);
        }
        travel.Stop(); selected = 0; triedMount = false; mountWait = emptySince = 0; chase.Reset(); approach.Reset();
        state = defer ? "접근 실패 · 60초간 제외" : "돌발 대기";
    }
    void Field(Vector3 pos, long now)
    {
        rotation.Manual = settings.Manual;
        var manager = FateManager.Instance();
        ushort local = manager == null ? (ushort)0 : Arrival.Current(manager->GetCurrentFateId(),
            manager->CurrentFate == null ? (ushort)0 : manager->CurrentFate->FateId);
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
            Arrival.Horizontal(pos, fate.Position) <= fate.Radius + 2;
        if (complete) { LeaveField(now, false); return; }
        if (rotation.InField)
        {
            if (!inside)
            {
                targets.Target = null;
                dodge.Update(settings.Dodge, float.PositiveInfinity, settings.Dodge && presets.Danger(pos, fate?.Position ?? pos, 0), now);
            }
            if (!inside && !rotation.Track(false, fate != null, complete, now)) { LeaveField(now, false); return; }
            if (!inside)
            {
                if (fate == null || fate.State != FateState.Running || !Arrival.Search(Arrival.Horizontal(pos, fate.Position), cond[ConditionFlag.InCombat], dodge.Avoiding, ce.Imminent))
                { travel.Stop(); state = "돌발 재인식 대기"; return; }
            }
        }
        if (fate == null || fate.State != FateState.Running) { LeaveField(now, false); return; }
        float distance = Arrival.Horizontal(pos, fate.Position);
        if ((inside || distance < Math.Max(8, fate.Radius + 3)) && Dismount(now, distance > 6)) return;
        if (!inside && !triedMount && settings.Mount && distance > Math.Max(65, fate.Radius + 20) &&
            !cond[ConditionFlag.InCombat] && !cond[ConditionFlag.Mounted] && !ce.Imminent)
        {
            triedMount = true;
            var am = ActionManager.Instance();
            if (am != null && am->GetActionStatus(ActionType.GeneralAction, 9) == 0 && am->UseAction(ActionType.GeneralAction, 9))
            { mountWait = now + 3000; state = "탑승 대기"; return; }
        }
        if (!inside && !cond[ConditionFlag.Mounted] && now < mountWait && !cond[ConditionFlag.InCombat]) return;
        var mobs = objects.OfType<IBattleNpc>().Where(o => o.Address != 0 && (o.BattleNpcKind == BattleNpcSubKind.Combatant || MobId(o) == selected) &&
            !o.IsDead && o.IsTargetable && o.StatusFlags.HasFlag(StatusFlags.Hostile) &&
            (o.StatusFlags & (StatusFlags.PartyMember | StatusFlags.AllianceMember | StatusFlags.Friend)) == 0).ToList();
        List<Threat> Threats() => radius <= 0 ? [] : mobs.Where(m => MobId(m) == 0 &&
            !m.StatusFlags.HasFlag(StatusFlags.InCombat) && Vector3.DistanceSquared(m.Position, pos) < 4225)
            .Select(m => new Threat(m.Position, Threat.Classify(m.BaseId), m.Rotation)).ToList();
        if (inside)
        {
            // Same enemy check RSR uses (Blizzard PvE, target legality only).
            var aim = mobs.Where(m => m.Address != 0 && Rules.Target(selected, local, MobId(m)) &&
                ActionManager.CanUseActionOnTarget(142, (Obj*)m.Address) &&
                Arrival.Horizontal(m.Position, fate.Position) <= fate.Radius + 3)
                .OrderByDescending(m => m.GameObjectId == targets.Target?.GameObjectId)
                .ThenBy(m => Vector3.Distance(pos, m.Position)).FirstOrDefault();
            if (targets.SoftTarget is { } soft && soft.GameObjectId != aim?.GameObjectId) targets.SoftTarget = null;
            if (targets.Target?.GameObjectId != aim?.GameObjectId) targets.Target = aim;
            if (aim != null || rotation.InField) rotation.Field(true, now);
            if (rotation.InField && objects.LocalPlayer is { } self) defense.Update(settings.Defense, cond[ConditionFlag.InCombat], self.CurrentHp, self.MaxHp, settings.DefenseHp, now, services.RequestDefense);
            state = aim == null ? "돌발 대상 대기" : aim.Name.TextValue;
            if (aim == null)
            {
                bool yieldMove = dodge.Update(settings.Dodge, float.PositiveInfinity, settings.Dodge && presets.Danger(pos, fate.Position, 0), now);
                chase.Reset(); approach.Reset();
                bool fighting = cond[ConditionFlag.InCombat];
                if (Arrival.Search(distance, fighting, yieldMove, ce.Imminent))
                {
                    emptySince = 0;
                    state = "하차 후 돌발 안쪽 탐색 · " + fate.Name.TextValue;
                    if (!travel.Go(pos, fate.Position, Threats(), radius, now)) LeaveField(now, true);
                    return;
                }
                travel.Stop();
                if (fighting || yieldMove || ce.Imminent) { emptySince = 0; state = yieldMove ? "장판 회피 중" : "다음 돌발 대상 확인 중"; return; }
                if (emptySince == 0) emptySince = now;
                state = $"공격 가능한 돌발 몹 대기 · {(now - emptySince) / 1000}/15초";
                if (now - emptySince >= 15000) LeaveField(now, true);
                return;
            }
            emptySince = 0;
            float gap = Vector3.Distance(pos, aim.Position) - aim.HitboxRadius;
            if (targets.Target?.GameObjectId != aim.GameObjectId) { chase.Reset(); travel.Stop(); return; }
            bool danger = settings.Dodge && presets.Danger(pos, aim.Position, aim.HitboxRadius);
            bool fallback = approach.NeedsPath(aim.GameObjectId, pos, gap, danger || dodge.Avoiding, now);
            if (dodge.Update(settings.Dodge, fallback ? float.PositiveInfinity : gap, danger, now))
            {
                chase.Reset(); travel.Stop(); return;
            }
            if (fallback) state = "대상 재접근 · " + aim.Name.TextValue;
            if (chase.Follow(aim.GameObjectId, gap))
            {
                if (!travel.Go(pos, aim.Position, Threats(), radius, now)) LeaveField(now, true);
            }
            else travel.Stop();
            return;
        }
        state = "이동 · " + fate.Name.TextValue;
        if (distance < 3)
        {
            state = "돌발 참가 ID 확인 중"; travel.Stop();
            if (emptySince == 0) emptySince = now;
            if (now - emptySince > 12000) LeaveField(now, true);
            return;
        }
        emptySince = 0;
        if (!travel.Go(pos, fate.Position, Threats(), radius, now)) LeaveField(now, true);
    }
}
