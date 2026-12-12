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
    float radius = 16;
    long next, ceLast, travelWait, confirmUntil;
    string state = "지역을 선택하면 시작합니다.";
    public Plugin(IDalamudPluginInterface api, IFramework framework, ICommandManager cmds,
        IObjectTable objects, ITargetManager targets, IClientState client, ICondition cond,
        IFateTable fates, IGameGui gui, IDataManager data)
    {
        this.api = api; this.framework = framework; this.cmds = cmds; this.objects = objects; this.targets = targets;
        this.client = client; this.cond = cond; this.fates = fates; this.gui = gui; this.data = data;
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
        if (ImGui.Begin("보즈야 전선 도우미  ·  KR 0.2", ref open, ImGuiWindowFlags.AlwaysAutoResize))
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
            ImGui.SliderFloat("우회 반경 (m)", ref radius, 0, 30);
            ImGui.Separator();
            ImGui.TextUnformatted($"{(run ? pad?.Area + "구역" : "대기")}  ·  RSR {rotation.Active}");
            ImGui.TextUnformatted(travel.Loading ? "이동 지도 로딩 대기" : state);
            if (!run && ImGui.Button("연동 점검")) Check();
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
            if (me.IsDead) { travel.Stop(); rotation.Set(Mode.Off); state = "부활 대기"; return; }
            if (now < next) return;
            next = now + 100;
            var pos = me.Position;
            var container = DynamicEventContainer.GetInstance();
            var current = container == null ? null : container->GetCurrentEvent();
            if (current != null && Rules.Regular(map, current->DynamicEventId) &&
                current->State is DynamicEventState.Warmup or DynamicEventState.Battle)
            {
                travel.Stop(); selected = 0; ceLast = now;
                away = Rules.MustReturn(map, pad!.Area, pos);
                home = false;
                state = "긴급 교전 · " + current->Name.ToString();
                rotation.Set(Mode.Auto); return;
            }
            if (ceLast != 0)
            {
                if (now - ceLast < 2500) return;
                rotation.Set(Mode.Off); ceLast = 0; home = away; travelWait = 0;
            }
            if (ce.Poll(map, now))
            {
                travel.Stop();
                if (rotation.Active == Mode.Henched) targets.Target = null;
                state = "긴급 교전 입장 대기"; return;
            }
            if (home) { ReturnHome(pos, now); return; }
            Field(pos, now);
        }
        catch (Exception e) { Stop(); state = "중단 · " + e.Message; open = true; }
    }
    void ReturnHome(Vector3 pos, long now)
    {
        if (Rules.Arrived(pad!, pos)) { returning = home = away = false; travel.Stop(); travelWait = confirmUntil = 0; return; }
        if (cond[ConditionFlag.InCombat]) { state = "전투 종료 대기"; return; }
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
                travel.Go(pos, stone.Position + Vector3.Normalize(delta) * 2.4f, [], 0, now); return;
            }
            travel.Stop();
            if (services.Teleport(pad!.Name)) { travelWait = now + 12000; state = "선택 구역 전송 대기"; }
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
        { returning = true; confirmUntil = now + 5000; travelWait = now + 12000; state = "데존 시전"; }
    }
    static ushort MobId(IBattleNpc m) => ((Obj*)m.Address)->FateId;
    void Field(Vector3 pos, long now)
    {
        var manager = FateManager.Instance();
        ushort local = manager == null ? (ushort)0 : manager->GetCurrentFateId();
        var list = fates.Where(f => f.State == FateState.Running && f.Progress < 100 && f.Position != Vector3.Zero &&
            float.IsFinite(f.Position.LengthSquared()) && Rules.Area(map, f.Position) == pad!.Area).ToList();
        var fate = list.FirstOrDefault(f => f.FateId == selected);
        if (fate == null && rotation.Active != Mode.Henched)
            fate = list.FirstOrDefault(f => f.FateId == local) ?? list.MinBy(f => Vector3.Distance(pos, f.Position));
        if (fate != null) selected = fate.FateId;
        bool inside = fate != null && local == selected && Vector3.Distance(pos, fate.Position) <= fate.Radius + 2;
        var mobs = objects.OfType<IBattleNpc>().Where(o => o.BattleNpcKind == BattleNpcSubKind.Combatant &&
            !o.IsDead && o.IsTargetable && o.StatusFlags.HasFlag(StatusFlags.Hostile)).ToList();
        if (inside || rotation.Active == Mode.Henched)
        {
            var aim = inside ? mobs.Where(m => Rules.Target(selected, local, MobId(m)) &&
                Vector3.Distance(m.Position, fate!.Position) <= fate.Radius + 3)
                .OrderByDescending(m => m.GameObjectId == targets.Target?.GameObjectId)
                .ThenBy(m => Vector3.Distance(pos, m.Position)).FirstOrDefault() : null;
            if (targets.Target?.GameObjectId != aim?.GameObjectId) targets.Target = aim;
            if (rotation.Field(inside, now))
            {
                state = aim == null ? "돌발 대상 대기" : aim.Name.TextValue;
                if (aim != null && Vector3.Distance(pos, aim.Position) > aim.HitboxRadius + 2.5f)
                    travel.Go(pos, aim.Position, mobs.Where(m => MobId(m) != selected).Select(m => m.Position).ToList(), radius, now);
                else travel.Stop();
                return;
            }
        }
        if (fate == null) { selected = 0; travel.Stop(); state = "돌발 대기"; return; }
        state = "이동 · " + fate.Name.TextValue;
        if (Vector3.Distance(pos, fate.Position) < 3) { travel.Stop(); return; }
        travel.Go(pos, fate.Position, mobs.Where(m => MobId(m) != selected).Select(m => m.Position).ToList(), radius, now);
    }
}
