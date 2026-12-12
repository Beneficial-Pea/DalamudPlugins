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
    readonly IUnlockState unlocks;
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
    readonly EntryPlan entry = new();
    readonly ReturnBudget transfers = new();
    readonly CampRoute campRoute = new();
    readonly Selection selection = new();
    readonly AdvancePlan advance = new();
    readonly List<Sight> sightings = [];
    ushort movingAhead;
    string upcomingName = "";
    long mountWait, nextDismount, emptySince;
    bool triedMount;
    long dismountStarted;

    float radius => settings.Radius;

    long next, ceLast, travelWait, confirmUntil;
    string state = "지역을 선택하면 시작합니다.";
    public Plugin(IDalamudPluginInterface api, IFramework framework, ICommandManager cmds,
        IObjectTable objects, ITargetManager targets, IClientState client, ICondition cond,
        IFateTable fates, IGameGui gui, IDataManager data, IUnlockState unlocks)
    {
        this.api = api; this.framework = framework; this.cmds = cmds; this.objects = objects; this.targets = targets;
        this.client = client; this.cond = cond; this.fates = fates; this.gui = gui; this.data = data; this.unlocks = unlocks;
        settings = api.GetPluginConfig() as Options ?? new();
        services = new(api); travel = new(services); ce = new(gui);
        rotation = new(services.SetRotation) { Manual = settings.Manual };
        presets = new(api); dodge = new(presets);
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
        try { EndFarm(); } catch (Exception e) { state = e.Message; farming = 0; }
        ResetProofs();
        farmWindow.Reset(); observed.Clear(); focus = 0; nextScan = 0;
        dodge.Release();
        ResetAdvance();
        run = false; selected = 0; ceLast = travelWait = confirmUntil = 0; returning = away = home = false; ce.Reset();
        chase.Reset(); approach.Reset(); transfers.Reset(); campRoute.Reset(); dismountStarted = mountWait = emptySince = 0; triedMount = false;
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
    uint visitedZone;
    void OpenConfigOnEntry()
    {
        if (!client.IsLoggedIn) { visitedZone = 0; return; }
        uint zone = client.TerritoryType;
        // A temporary zero or missing player during an aethernet transfer is not an exit.
        if (zone == 0 || zone == visitedZone) return;
        if (zone is not (920 or 975)) { visitedZone = zone; return; }
        if (objects.LocalPlayer == null || cond[ConditionFlag.BetweenAreas] || cond[ConditionFlag.BetweenAreas51] ||
            cond[ConditionFlag.WatchingCutscene] || cond[ConditionFlag.WatchingCutscene78] ||
            cond[ConditionFlag.OccupiedInCutSceneEvent]) return;

        visitedZone = zone;
        if (!settings.OpenConfigOnEntry) return;
        if (!configWindow.IsOpen) ShowConfig();
        else if (editZone != zone)
        {
            editZone = zone;
            area = 0;
            filter = "";
        }
    }
    void Tick(IFramework _)
    {
        OpenConfigOnEntry();
        if (!run) return;
        try
        {
            long now = Environment.TickCount64;
            if (!client.IsLoggedIn) { Stop(); return; }
            bool loading = cond[ConditionFlag.BetweenAreas] || cond[ConditionFlag.BetweenAreas51];
            if (client.TerritoryType != map && !(loading && client.TerritoryType == 0)) { Stop(); return; }
            var me = objects.LocalPlayer;
            if (me == null || loading)
            {
                campRoute.Reset();
                if (home) state = $"{pad!.Area}구역 이동 · 로딩 중";
                travel.Stop(); dodge.Update(settings.Dodge, float.PositiveInfinity, false, now);
                return;
            }
            if (me.IsDead) { ResetProofs(); EndFarm(); ResetAdvance(); approach.Reset(); dodge.Update(settings.Dodge, float.PositiveInfinity, false, now); dismountStarted = emptySince = 0; travel.Stop(); rotation.Set(Mode.Off); state = "부활 대기"; return; }
            if (now < next) return;
            next = now + 100;
            var pos = me.Position;
            if (!cond[ConditionFlag.Mounted]) dismountStarted = 0;
            var container = DynamicEventContainer.GetInstance();
            var current = container == null ? null : container->GetCurrentEvent();
            if (current != null && Rules.Regular(map, current->DynamicEventId) &&
                current->State is DynamicEventState.Warmup or DynamicEventState.Battle)
            {
                if (ceLast == 0) { ResetProofs(); EndFarm(); ResetAdvance(); emptySince = 0; ce.Reset(); transfers.Reset(); campRoute.Reset(); chase.Reset(); mountWait = travelWait = confirmUntil = 0; returning = false; triedMount = false; }
                travel.Stop(); selected = 0; ceLast = now;
                away = Sector.Ce(map, current->DynamicEventId) != pad!.Area;
                home = false;
                state = "긴급 교전 · " + current->Name.ToString();
                Guard(pos, now); rotation.Set(Mode.Auto); return;
            }
            if (ceLast != 0)
            {
                Guard(pos, now); rotation.Set(Mode.Off);
                if (now - ceLast < 2500) return;
                ceLast = 0; home = away; travelWait = 0;
            }
            if (proofs.Talking)
            {
                HandleProofs(pos, now);
                return;
            }
            if (!settings.Ce && ce.Info.Length > 0) ce.Reset();
            if (settings.Ce && ce.Poll(map, now, settings.BlockedCes))
            {
                EndFarm(); ResetAdvance(); travel.Stop();
                Guard(pos, now); if (rotation.InField) targets.Target = null;
                state = "긴급 교전 입장 대기"; return;
            }
            if ((!rotation.InField || farming != 0) && Guard(pos, now))
            {
                travel.Stop(); state = "장판 회피 중"; return;
            }
            if (HandleProofs(pos, now)) return;
            // Returning to the entrance (including after revival) must not leave
            // an idle runner waiting at the wrong camp.
            if (!home && selected == 0 && farming == 0 && movingAhead == 0 &&
                !cond[ConditionFlag.InCombat] && CampRoute.NeedsTransferFromBase(map, pad!, pos))
            {
                home = true;
                transfers.Reset(); campRoute.Reset();
                travelWait = confirmUntil = 0;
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
    Vector3? blockedStep;
    bool Guard(Vector3 pos, long now)
    {
        Vector3 step = blockedStep ?? (settings.Dodge ? travel.Ahead(pos) : pos);
        bool danger = settings.Dodge && presets.Danger(pos, step, 0);
        blockedStep = danger ? step : null;
        return dodge.Update(settings.Dodge, float.PositiveInfinity, danger, now);
    }
    void ReturnHome(Vector3 pos, long now)
    {
        var target = proofs.Active ? Rules.Pads(map)[0] : pad!;
        string destination = proofs.Active ? "의정관 진지" : $"{target.Area}구역";
        if (Rules.Arrived(target, pos))
        {
            returning = home = away = false;
            travel.Stop(); campRoute.Reset(); transfers.Reset();
            travelWait = confirmUntil = 0;
            state = $"{destination} 에테라이트 도착";
            return;
        }
        if (cond[ConditionFlag.InCombat]) { travel.Stop(); state = "전투 종료 대기"; return; }
        if (!transfers.Allow(now) && now >= travelWait) { Stop(); state = "거점 이동 실패 · 에테라이트 해금, Lifestream 및 데존 확인"; Show(); return; }
        if (Dismount(now)) return;
        if (now < confirmUntil && Recruitment.Confirm(gui, s => !s.Contains("취소") && (s.Contains("데존") || s.Contains("귀환하시겠") || s.Contains("귀환하겠")))) confirmUntil = 0;
        bool atBase = Rules.AtBase(map, pos);
        if (atBase)
        {
            away = false;
            if (returning) { travelWait = confirmUntil = 0; returning = false; }
        }
        if (now < travelWait) return;
        var plan = campRoute.Next(map, target, pos, away, now);
        if (plan.Step == CampStep.Approach)
        {
            state = $"{destination} 이동 · 에테라이트 접근 중";
            if (!travel.Go(pos, plan.Point, [], 0, now))
            { Stop(); state = "에테라이트 접근 실패 · 이동 경로 확인"; Show(); }
            return;
        }
        travel.Stop();
        if (plan.Step == CampStep.Settle)
        {
            state = $"{destination} 이동 · 에테라이트 연결 중";
            return;
        }
        if (plan.Step == CampStep.Transfer)
        {
            if (services.TransferBusy())
            {
                state = "Lifestream 작업 완료 대기";
                travelWait = now + 500;
                return;
            }
            if (services.Teleport(target.Name))
            {
                transfers.Sent(); travelWait = now + 12000;
                state = $"{destination} 에테라이트 전송 대기";
            }
            else
            {
                travelWait = now + 1000;
                state = "에테라이트 전송 재시도";
            }
            return;
        }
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
        readProofAt = 0;
        dodge.Update(settings.Dodge, float.PositiveInfinity, false, now);
        entry.Reset();
        if (defer && selected != 0) selection.Defer(selected, now);
        if (rotation.InField)
        {
            targets.Target = null;
            rotation.Set(Mode.Off);
        }
        travel.Stop(); selected = 0; triedMount = false; mountWait = emptySince = 0; chase.Reset(); approach.Reset();
        state = defer ? "접근 실패 · 60초간 제외" : "돌발 대기";
    }
    List<IBattleNpc> Hostiles() => objects.OfType<IBattleNpc>().Where(o => o.Address != 0 && (o.BattleNpcKind == BattleNpcSubKind.Combatant || (selected != 0 && MobId(o) == selected)) &&
            !o.IsDead && o.IsTargetable && o.StatusFlags.HasFlag(StatusFlags.Hostile) &&
            (o.StatusFlags & (StatusFlags.PartyMember | StatusFlags.AllianceMember | StatusFlags.Friend)) == 0).ToList();
    List<Threat> Threats(List<IBattleNpc> mobs, Vector3 pos, ulong skip = 0) => radius <= 0 ? [] : mobs.Where(m => m.GameObjectId != skip && MobId(m) == 0 &&
            !m.StatusFlags.HasFlag(StatusFlags.InCombat) && Vector3.DistanceSquared(m.Position, pos) < 8100)
            .Select(m => new Threat(m.Position, Threat.Classify(m.BaseId), m.Rotation)).ToList();
    bool MountUnlocked(uint id) => client.IsLoggedIn && data.GetExcelSheet<Mount>().GetRowOrDefault(id) is { } row && unlocks.IsMountUnlocked(row);
    bool MountForTrip(float distance, float eventRadius, long now)
    {
        if (!triedMount && settings.Mount && distance > Math.Max(65, eventRadius + 20) &&
            !cond[ConditionFlag.InCombat] && !cond[ConditionFlag.Mounted] && !ce.Imminent)
        {
            triedMount = true;
            var am = ActionManager.Instance();
            uint chosen = settings.MountId;
            var summon = Summon.Resolve(chosen, MountUnlocked);
            if (!summon.HasValue) return false;
            var type = chosen == 0 ? ActionType.GeneralAction : ActionType.Mount;
            if (am != null && am->GetActionStatus(type, summon.Value) == 0 && am->UseAction(type, summon.Value))
            { mountWait = now + 3000; state = "탑승 대기"; return true; }
        }
        if (!cond[ConditionFlag.Mounted] && now < mountWait && !cond[ConditionFlag.InCombat]) return true;
        return false;
    }
    void ResetAdvance()
    {
        advance.Reset(); entry.Reset(); blockedStep = null;
        movingAhead = 0;
        upcomingName = "";
    }
    void MoveAhead(Vector3 pos, long now)
    {
        if (!settings.Advance || !advance.CanMove(selected, cond[ConditionFlag.InCombat], ce.Imminent))
        {
            travel.Stop();
            if (movingAhead != 0) { triedMount = false; movingAhead = 0; }
            state = ce.Imminent ? "긴급 교전 입장 대기" : Rules.Arrived(pad!, pos)
                ? $"{pad!.Area}구역 에테라이트 · 돌발 대기" : "돌발 대기";
            return;
        }
        var goal = advance.Next;
        if (movingAhead != goal.Id)
        {
            travel.Stop();
            movingAhead = goal.Id;
            triedMount = false;
        }
        float distance = Arrival.Horizontal(pos, goal.Position);
        if (distance <= 12)
        {
            travel.Stop(); state = "예정 위치 도착 · 시작 대기"; return;
        }
        if (MountForTrip(distance, 0, now)) return;
        state = "다음 돌발로 미리 이동 중";
        if (!travel.Go(pos, goal.Position, Threats(Hostiles(), pos), radius, now))
        {
            // A speculative route must never block the actual skirmish.
            advance.Drop(goal.Id);
            movingAhead = 0; triedMount = false;
            state = "미리 이동 실패 · 실제 돌발 대기";
        }
    }
    void EnterField(Vector3 pos, Vector3 center, float extent, List<Threat> threats, long now)
    {
        var goal = entry.SafeGoal(pos, center, extent, threats, radius);
        if (Arrival.Horizontal(pos, goal) <= 2.5f)
        {
            travel.Stop();
            if (emptySince == 0) emptySince = now;
            state = "돌발 참가 ID 확인 중";
            if (now - emptySince < 3000) return;
        }
        else
        {
            emptySince = 0;
            if (travel.Go(pos, goal, threats, radius, now, strict: Arrival.Horizontal(pos, center) < extent + 8)) return;
        }
        travel.Stop();
        emptySince = 0;
        if (!entry.Retry()) LeaveField(now, true);
        else state = "돌발 안쪽 경로 재탐색";
    }
    void Field(Vector3 pos, long now)
    {
        rotation.Manual = settings.Manual;
        var manager = FateManager.Instance();
        ushort local = manager == null ? (ushort)0 : Arrival.Current(manager->GetCurrentFateId(),
            manager->CurrentFate == null ? (ushort)0 : manager->CurrentFate->FateId);
        var list = fates.Where(f => Sector.Fate(map, f.FateId) == pad!.Area && f.Position != Vector3.Zero &&
            float.IsFinite(f.Position.LengthSquared())).ToList();
        var chain = settings.Farm ? SummonChain.Pick(map, pad!.Area, settings.FarmChains) : null;
        if (chain != null) ObserveFarm(chain, pos, now);
        ushort nextFocus = chain != null && settings.FocusChain ? chain.Ce : (ushort)0;
        if (focus != nextFocus)
        {
            focus = nextFocus;
            if (movingAhead != 0) { travel.Stop(); triedMount = false; }
            advance.Reset(); movingAhead = 0; upcomingName = "";
        }
        bool available = chain != null && farmWindow.Available(chain,
            list.Any(f => chain.Fates.Contains(f.FateId) && f.State is FateState.Preparing or FateState.Running),
            ChainOpen(chain), now);
        if (chain == null) farmWindow.Reset();
        if (chain != null && settings.FocusChain && selected == 0)
            list.RemoveAll(f => !chain.Fates.Contains(f.FateId));
        if (settings.Advance)
        {
            sightings.Clear();
            foreach (var row in list)
            {
                var phase = row.State switch
                {
                    FateState.Preparing => Phase.Preparing,
                    FateState.Running => Phase.Running,
                    FateState.Failed => Phase.Failed,
                    FateState.Ended or FateState.Ending => Phase.Finished,
                    _ => Phase.Other
                };
                sightings.Add(new(row.FateId, row.Position, phase, row.Progress));
            }
            ushort last = advance.Next.Id;
            advance.Observe(map, pad!.Area, pos, sightings, settings.Blocked, selection, now, services.Resolve1617);
            if (last != advance.Next.Id) upcomingName = advance.Next.Id == 0 ? "" : ActivityName(advance.Next.Id, false);
        }
        else if (movingAhead != 0 || advance.Next.Id != 0)
        {
            if (movingAhead != 0) { travel.Stop(); triedMount = false; }
            ResetAdvance();
        }
        list.RemoveAll(f => settings.Blocked.Contains(f.FateId));
        if (selected != 0 && settings.Blocked.Contains(selected)) { LeaveField(now, false); return; }
        if (selected == 0)
        {
            var live = list.Where(f => f.State == FateState.Running && f.Progress < 100)
                .Select(f => new Candidate(f.FateId, Vector3.Distance(pos, f.Position), f.Progress, (int)f.TimeRemaining));
            if (chain != null)
                selected = selection.Pick(live.Where(f => chain.Fates.Contains(f.Id)), local, settings.Limit, settings.MinTime, now);
            if (selected == 0) selected = selection.Pick(live, local, settings.Limit, settings.MinTime, now);
            if (selected == 0 && chain != null && available && local == 0 && !ce.Imminent &&
                (!settings.Advance || advance.Next.Id == 0) && (!cond[ConditionFlag.InCombat] || farming == chain.Ce))
            {
                Farm(chain, pos, now); return;
            }
            EndFarm();
            if (selected == 0)
            {
                MoveAhead(pos, now);
                if (chain != null && !available && !ce.Imminent && movingAhead == 0)
                    state = "소환 몹 사냥 중지 · 연계 교전 대기";
                return;
            }
            entry.Reset();
            if (movingAhead != 0 && movingAhead != selected) { travel.Stop(); triedMount = false; }
            movingAhead = 0;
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
                if (fate == null || fate.State != FateState.Running || dodge.Avoiding || ce.Imminent)
                { travel.Stop(); state = "돌발 재인식 대기"; return; }
            }
        }
        if (fate == null || fate.State != FateState.Running) { LeaveField(now, false); return; }
        float distance = Arrival.Horizontal(pos, fate.Position);
        if (!inside && MountForTrip(distance, fate.Radius, now)) return;
        var mobs = Hostiles();
        var threats = Threats(mobs, pos);
        if (cond[ConditionFlag.Mounted])
        {
            bool close = inside && mobs.Any(m => MobId(m) == selected && Arrival.Horizontal(pos, m.Position) < 12 + m.HitboxRadius);
            if (!EntryPlan.Dismount(distance, fate.Radius, close || entry.AtAlternate(pos)))
            {
                state = "돌발 안쪽 진입 · " + fate.Name.TextValue;
                EnterField(pos, fate.Position, fate.Radius, threats, now); return;
            }
            if (Dismount(now, distance > 6)) return;
        }
        if (inside)
        {
            // Same enemy check RSR uses (Blizzard PvE, target legality only).
            var pick = mobs.Where(m => m.Address != 0 && Rules.Target(selected, local, MobId(m)) &&
                ActionManager.CanUseActionOnTarget(142, (Obj*)m.Address) &&
                Arrival.Horizontal(m.Position, fate.Position) <= fate.Radius + 3)
                .Select(m => (Mob: m, Route: PullRoute.Choose(pos, m.Position, m.HitboxRadius, fate.Position, fate.Radius, threats, radius)))
                .Where(x => x.Route.Risk < 3 || Arrival.Horizontal(pos, x.Mob.Position) <= x.Mob.HitboxRadius + 2.9f)
                .OrderBy(x => x.Route.Risk >= 2)
                .ThenByDescending(x => x.Mob.GameObjectId == targets.Target?.GameObjectId)
                .ThenBy(x => x.Route.Risk)
                .ThenBy(x => Arrival.Horizontal(pos, x.Mob.Position)).FirstOrDefault();
            var aim = pick.Mob;
            if (targets.SoftTarget is { } soft && soft.GameObjectId != aim?.GameObjectId) targets.SoftTarget = null;
            if (targets.Target?.GameObjectId != aim?.GameObjectId) targets.Target = aim;
            if (aim != null || rotation.InField) rotation.Field(true, now);
            if (rotation.InField && objects.LocalPlayer is { } self) defense.Update(settings.Defense, cond[ConditionFlag.InCombat], self.CurrentHp, self.MaxHp, settings.DefenseHp, now, services.RequestDefense);
            state = aim == null ? "돌발 대상 대기" : aim.Name.TextValue;
            if (aim == null)
            {
                bool yieldMove = dodge.Update(settings.Dodge, float.PositiveInfinity, settings.Dodge && presets.Danger(pos, fate.Position, 0), now);
                chase.Reset(); approach.Reset();
                if (!entry.AtAlternate(pos) && Arrival.Search(distance, yieldMove, ce.Imminent))
                {
                    state = "하차 후 돌발 안쪽 탐색 · " + fate.Name.TextValue;
                    EnterField(pos, fate.Position, fate.Radius, threats, now);
                    return;
                }
                travel.Stop();
                if (yieldMove || ce.Imminent) { emptySince = 0; state = yieldMove ? "장판 회피 중" : "긴급 교전 입장 대기"; return; }
                if (emptySince == 0) emptySince = now;
                state = $"공격 가능한 돌발 몹 대기 · {(now - emptySince) / 1000}/15초";
                if (now - emptySince >= 15000) LeaveField(now, true);
                return;
            }
            emptySince = 0; entry.Reset();
            float gap = Arrival.Horizontal(pos, aim.Position) - aim.HitboxRadius;
            if (targets.Target?.GameObjectId != aim.GameObjectId) { chase.Reset(); travel.Stop(); return; }
            bool danger = settings.Dodge && presets.Danger(pos, aim.Position, aim.HitboxRadius);
            bool fallback = approach.NeedsPath(aim.GameObjectId, pos, gap, danger || dodge.Avoiding, now);
            bool cautious = pick.Route.Risk > 0;
            if (dodge.Update(settings.Dodge, fallback || cautious ? float.PositiveInfinity : gap, danger, now))
            {
                chase.Reset(); travel.Stop(); return;
            }
            if (fallback) state = "대상 재접근 · " + aim.Name.TextValue;
            if (pick.Route.Risk < 3 && chase.Follow(aim.GameObjectId, gap))
            {
                if (cautious) state = "일반 몹 우회 · " + aim.Name.TextValue;
                if (!travel.Go(pos, pick.Route.Point, threats, radius, now, strict: true)) LeaveField(now, true);
            }
            else travel.Stop();
            return;
        }
        state = (distance < fate.Radius + 8 ? "돌발 안쪽 진입 · " : "이동 · ") + fate.Name.TextValue;
        EnterField(pos, fate.Position, fate.Radius, threats, now);
    }
}
