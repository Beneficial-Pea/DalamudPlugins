using BozjaKR.UI;
using Dalamud.Game.ClientState.Conditions;
using FateState = Dalamud.Game.ClientState.Fates.FateState;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using System.Numerics;
using static BozjaKR.UI.OcelotWidgets;
namespace BozjaKR;

public unsafe partial class Plugin
{
    readonly WindowSystem windows = new("BozjaKR");
    readonly PanelWindow mainWindow, configWindow;
    readonly MenuState menu = new();
    readonly Dictionary<(uint, bool), Activity[]> catalog = [];
    static readonly MenuPage[] pages = [
        new("자동화","automation","자동 모드",FontAwesomeIcon.Play),
        new("자동화","movement","이동",FontAwesomeIcon.Running),
        new("자동화","combat","전투",FontAwesomeIcon.ShieldAlt),
        new("활동 선택","fate","일반 교전",FontAwesomeIcon.Flag),
        new("활동 선택","ce","긴급 교전",FontAwesomeIcon.Bolt),
        new("활동 선택","farm","소환 몹 사냥",FontAwesomeIcon.Crosshairs),
        new("일반","ui","화면",FontAwesomeIcon.Desktop),
        new("일반","deps","플러그인 연동",FontAwesomeIcon.Plug)];
    static readonly MenuTexts labels = new("설정 검색", "검색 결과 없음", "메뉴 접기", "메뉴 펼치기");
    string pageId = "automation", filter = "", checkResult = "";
    int area;
    uint editZone;
    bool dirty, expandOnEntry, selectAutoTab;
    bool Compact => settings.Compact && !expandOnEntry;
    void CompactToggle()
    {
        bool compact = Compact;
        if (!ImGui.Checkbox("간략히", ref compact)) return;
        expandOnEntry = false;
        settings.Compact = compact;
        dirty = true;
    }
    void Draw() { windows.Draw(); if (dirty && !ImGui.IsAnyItemActive()) SaveChanges(); }
    void SaveChanges() { if (dirty) { api.SavePluginConfig(settings); dirty = false; } }
    void OpenPage(string id)
    {
        if (!configWindow.IsOpen || id != pageId) { editZone = client.TerritoryType == 975 ? 975u : 920u; area = 0; filter = ""; menu.Search = ""; }
        pageId = id; configWindow.IsOpen = true;
    }
    sealed class PanelWindow : Window
    {
        readonly Plugin p;
        readonly bool config;
        readonly PanelLayout layout;
        public PanelWindow(Plugin owner, bool settings) : base(settings ? "BozjaKR 설정###bz.config" : "BozjaKR###bz.main")
        {
            p = owner; config = settings;
            layout = new(owner.settings.Compact);
            Size = config ? new Vector2(760, 620) : layout.Size;
            SizeCondition = ImGuiCond.FirstUseEver;
            SizeConstraints = new WindowSizeConstraints { MinimumSize = config ? PanelLayout.SettingsMinimum : layout.Minimum };
            if (!config) TitleBarButtons.Add(new TitleBarButton
            {
                Icon = FontAwesomeIcon.Cog,
                IconOffset = new Vector2(2, 2),
                Click = m => { if (m == ImGuiMouseButton.Left) { if (p.configWindow.IsOpen) p.configWindow.IsOpen = false; else p.ShowConfig(); } },
                ShowTooltip = () => ImGui.SetTooltip("설정")
            });
        }
        public override void OnClose()
        {
            if (!config) p.expandOnEntry = p.selectAutoTab = false;
        }
        public override void PreDraw()
        {
            OcelotTheme.Push();
            if (config) return;
            // Apply a remembered size only once per switch. Reapplying every frame
            // prevents the native bottom-right resize grip from tracking the mouse.
            SizeCondition = layout.ChangeMode(p.Compact) ? ImGuiCond.Always : ImGuiCond.FirstUseEver;
            SizeConstraints = new WindowSizeConstraints { MinimumSize = layout.Minimum };
            Size = layout.Size;
        }
        public override void PostDraw() => OcelotTheme.Pop();
        public override void Draw()
        {
            if (config) { p.DrawConfig(); return; }
            layout.Remember(ImGui.GetWindowSize() / ImGuiHelpers.GlobalScale);
            p.DrawMain();
        }
    }
    void StartFromField(uint zone, Rules.Pad camp)
    {
        if (objects.LocalPlayer is not { } me || cond[ConditionFlag.BetweenAreas] ||
            cond[ConditionFlag.BetweenAreas51]) return;
        var info = FFXIVClientStructs.FFXIV.Client.Game.UI.TerritoryInfo.Instance();
        int? sector = Sector.Current(zone, me.Position, info == null ? 0 : info->AreaPlaceNameId,
            info == null ? 0 : info->SubAreaPlaceNameId, CurrentFate());
        StartInSector(zone, camp, sector);
    }
    void StartInSector(uint zone, Rules.Pad camp, int? sector)
    {
        if (settings.Camp(zone) == 0 && sector > 0)
            camp = Rules.Pads(zone).First(c => c.Area == sector);
        // Unknown field position during a map update must not trigger Return.
        Start(zone, camp, sector.HasValue && sector != camp.Area);
    }
    void Start(uint zone, Rules.Pad camp, bool transfer)
    {
        if (!client.IsLoggedIn || client.TerritoryType != zone || camp.Area == 0) return;
        Stop(); if (!Check()) return;
        settings.Remember(zone, camp.Name); dirty = true;
        pad = camp; map = zone; run = true; home = transfer; state = home ? "이동 준비" : "돌발 대기";
    }
    string CampName(Rules.Pad camp) => data.GetExcelSheet<Lumina.Excel.Sheets.PlaceName>().GetRowOrDefault(camp.Name)?.Name.ToString() ?? $"#{camp.Name}";
    void DrawMain()
    {
        TitleBarPill("BozjaKR", run ? "실행 중" : "대기", run ? OcelotTheme.GoldBright : OcelotTheme.Slate);
        uint zone = client.TerritoryType;
        var camp = Activities.Preferred(zone, settings.Camp(zone));
        using (ImRaii.Disabled(!run && camp == null))
        {
            if (ImGuiComponents.IconButtonWithText(run ? FontAwesomeIcon.Stop : FontAwesomeIcon.Play, run ? "중지" : "시작"))
            { if (run) Stop(); else if (camp != null) StartFromField(zone, camp); }
        }
        ImGui.SameLine(); CompactToggle();
        string mode = $"RSR · {rotation.Active}";
        if (ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X + ImGui.CalcTextSize(mode).X
            <= ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X) ImGui.SameLine();
        ImGui.TextColored(OcelotTheme.GoldBright, mode);

        // Keep the controls and the gold frame outside the scrolling content.
        float scale = ImGuiHelpers.GlobalScale;
        using var outline = ImRaii.PushColor(ImGuiCol.Border, OcelotTheme.Gold with { W = 0.82f })
            .Push(ImGuiCol.ChildBg, OcelotTheme.NavyDark with { W = 0.38f });
        using var style = ImRaii.PushStyle(ImGuiStyleVar.ChildRounding, 8f * scale)
            .Push(ImGuiStyleVar.ChildBorderSize, MathF.Max(1f, scale))
            .Push(ImGuiStyleVar.WindowPadding, new Vector2(MathF.Round(8f * scale)));
        using var body = ImRaii.Child(Compact ? "bz.summary" : "bz.details", Vector2.Zero, true);
        if (!body) return;
        using var controlBorder = ImRaii.PushColor(ImGuiCol.Border, OcelotTheme.Border);
        using var wrap = ImRaii.TextWrapPos(0);
        ImGui.TextUnformatted(travel.Loading ? "이동 경로 준비 중" : travel.PlanningDetour ? "일반 몹 우회 경로 탐색 중" : state);
        if (ce.Info.Length > 0) ImGui.TextUnformatted(ce.Info);
        if (run && settings.ExchangeProofs && proofStatus.Length > 0) ImGui.TextWrapped(proofStatus);
        if (settings.Advance && advance.Next.Id != 0)
        {
            using var color = ImRaii.PushColor(ImGuiCol.Text, OcelotTheme.GoldBright);
            ImGui.TextUnformatted($"다음 돌발 · {(advance.Next.Preparing ? "준비 중" : "연계 예상")} · {upcomingName}");
        }
        if (rotation.InField) CombatStatus();
        else if (run && settings.Dodge && !Compact) ImGui.TextUnformatted("보모리 · " + dodge.Status);
        if (settings.ShowCounters) ImGui.TextUnformatted($"경로 {travel.Moves}  ·  복구 {travel.Recoveries}  ·  RSR 전환 {rotation.Commands}");
        if (Compact) return;
        ImGui.Separator();
        using var tabs = ImRaii.TabBar("bz.tabs");
        if (!tabs) return;
        var modeFlags = selectAutoTab ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
        selectAutoTab = false;
        using (var tab = ImRaii.TabItem("자동 모드", modeFlags))
            if (tab)
            {
                TabUnderline();
                using (Card("활동 구역", true))
                {
                    if (camp == null) ImGui.TextUnformatted("보즈야 남부전선 또는 자트노르 고원에서 시작하세요.");
                    else
                    {
                        ImGui.TextUnformatted(zone == 920 ? "보즈야 남부전선" : "자트노르 고원");
                        foreach (var c in Rules.Pads(zone).Where(p => p.Area > 0))
                        {
                            bool active = run && zone == map && pad == c;
                            string label = $"{c.Area}구역   {CampName(c)}" + (active ? (home ? "   · 이동 중" : "   · 진행 중") : "");
                            if (ImGui.RadioButton(ControlLabel(label, $"camp{c.Name}"), camp == c) &&
                                CampRoute.CanSelect(active, ceLast, travelWait, Environment.TickCount64))
                                Start(zone, c, true);
                        }
                        ImGui.TextDisabled("거점을 누르면 해당 에테라이트로 이동합니다.");
                    }
                }
                using (Card("빠른 설정"))
                {
                    Quick();
                    if (ImGui.Button("일반 교전 선택")) OpenPage("fate");
                    ContinueRow("긴급 교전 선택"); if (ImGui.Button("긴급 교전 선택")) OpenPage("ce");
                    ContinueRow("소환 몹 사냥"); if (ImGui.Button("소환 몹 사냥")) OpenPage("farm");
                    ContinueRow("전투 설정"); if (ImGui.Button("전투 설정")) OpenPage("combat");
                    if (selected != 0 && ImGui.Button("현재 돌발 제외")) dirty |= settings.Blocked.Add(selected);
                }
            }
        using (var tab = ImRaii.TabItem("월드"))
            if (tab) { TabUnderline(); World(zone); }
    }
    void World(uint zone)
    {
        if (!client.IsLoggedIn || objects.LocalPlayer == null || zone is not (920 or 975)) { ImGui.TextDisabled("대상 지역 밖입니다."); return; }
        ImGui.TextColored(OcelotTheme.GoldBright, "일반 교전");
        foreach (var f in fates)
        {
            int sector = Sector.Fate(zone, f.FateId);
            if (sector == 0) continue;
            Choice(new(f.FateId, sector, f.Name.TextValue), false);
            if (f.State == FateState.Preparing) ImGui.TextColored(OcelotTheme.GoldBright, "준비 중");
            else ImGui.ProgressBar(f.Progress / 100f, new Vector2(-1, 0), $"{f.Progress}%   ·   {Math.Max(0, f.TimeRemaining)}초");
        }
        ImGui.Separator(); ImGui.TextColored(OcelotTheme.GoldBright, "긴급 교전");
        var container = DynamicEventContainer.GetInstance();
        if (container == null) return;
        foreach (ref var ev in container->Events)
        {
            int sector = Sector.Ce(zone, ev.DynamicEventId);
            if (sector == 0 || ev.State is not (DynamicEventState.Register or DynamicEventState.Warmup or DynamicEventState.Battle)) continue;
            Choice(new(ev.DynamicEventId, sector, ev.Name.ToString()), true);
            ImGui.TextUnformatted($"{ev.State} · {ev.SecondsLeft}초");
        }
    }
    static string ControlLabel(string label, string id)
    {
        float width = ImGui.GetContentRegionAvail().X - CardPadding - ImGui.GetFrameHeight() - ImGui.GetStyle().ItemInnerSpacing.X;
        return PanelLayout.Wrap(label, width, static value => ImGui.CalcTextSize(value).X) + "###" + id;
    }
    static void SliderWidth(string label)
    {
        float width = ImGui.GetContentRegionAvail().X - CardPadding - ImGui.CalcTextSize(label).X - ImGui.GetStyle().ItemInnerSpacing.X;
        ImGui.SetNextItemWidth(Math.Max(1, Math.Min(ImGui.CalcItemWidth(), width)));
    }
    static void ContinueRow(string label)
    {
        var style = ImGui.GetStyle();
        float next = ImGui.GetItemRectMax().X + style.ItemSpacing.X;
        float end = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X - CardPadding;
        if (next + ImGui.CalcTextSize(label).X + 2 * style.FramePadding.X <= end)
            ImGui.SameLine();
    }
    void Quick()
    {
        dirty |= ImGui.Checkbox(ControlLabel("이동 시 자동 탑승", "Mount"), ref settings.Mount);
        if (ImGui.Checkbox(ControlLabel("전과 2천만 달성 시 인증서 3장 교환", "ExchangeProofs"), ref settings.ExchangeProofs))
        {
            dirty = true;
            if (!settings.ExchangeProofs && proofs.Active) Stop();
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("자트노르 고원에서만 작동합니다. 의정관에게 전과 2천만을 사용한 뒤 선택 구역으로 복귀합니다.");
        dirty |= ImGui.Checkbox(ControlLabel("다음 돌발 미리 이동", "Advance"), ref settings.Advance);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("진행할 돌발이 없을 때 선택 구역의 준비 중인 돌발이나 연계 예상 위치로 이동합니다.");
        dirty |= ImGui.Checkbox(ControlLabel("모든 구역의 긴급 교전 자동 신청 및 입장", "Ce"), ref settings.Ce);
    }
    void CombatStatus() => ImGui.TextUnformatted($"보모리 · {(settings.Dodge ? dodge.Status : "꺼짐")}   |   생존기 · {defense.Status}");
    string mountFilter = "";
    string MountName(uint id) => data.GetExcelSheet<Lumina.Excel.Sheets.Mount>().GetRowOrDefault(id)?.Singular.ToString() ?? $"#{id}";
    void MountPicker()
    {
        var selectedId = settings.MountId;
        string preview = selectedId == 0 ? "무작위 호출" : MountName(selectedId);
        ImGui.SetNextItemWidth(-CardPadding);
        if (ImGui.BeginCombo("##mount", preview))
        {
            try
            {
                if (ImGui.IsWindowAppearing()) { mountFilter = ""; ImGui.SetKeyboardFocusHere(); }
                ImGui.SetNextItemWidth(-1);
                ImGui.InputTextWithHint("##mountFilter", "보유 탈것 검색", ref mountFilter, 80);
                if (ImGui.Selectable("무작위 호출##roulette", selectedId == 0)) { settings.MountId = 0; dirty = true; }
                if (client.IsLoggedIn)
                {
                    foreach (var mount in data.GetExcelSheet<Lumina.Excel.Sheets.Mount>()
                        .Where(m => m.RowId != 0 && unlocks.IsMountUnlocked(m))
                        .Select(m => (Id: m.RowId, Name: m.Singular.ToString()))
                        .Where(m => !string.IsNullOrWhiteSpace(m.Name) && m.Name.Contains(mountFilter.Trim(), StringComparison.OrdinalIgnoreCase))
                        .OrderBy(m => m.Name))
                        if (ImGui.Selectable($"{mount.Name}##mount{mount.Id}", selectedId == mount.Id)) { settings.MountId = mount.Id; dirty = true; }
                }
                else ImGui.TextDisabled("로그인 후 보유 탈것을 선택할 수 있습니다.");
            }
            finally { ImGui.EndCombo(); }
        }
        if (selectedId != 0) ImGui.TextDisabled("선택한 탈것을 부를 수 없으면 걸어서 이동합니다.");
    }
    void DrawConfig()
    {
        string[] keywords = ["시작 진행률 시간 탑승 다음 돌발 미리 이동 연계 전과 의정관 인증서 교환", "탈것 우회 반경", "RSR 보모리 생존기 Manual Henched 회피 HP", "돌발 제외", "신청 입장", "파밍 소환 몹 사냥 연계 Mob Farm", "간략히 통계 입장 메인 창 자동 열기", "의존성 점검"];
        var hits = string.IsNullOrWhiteSpace(menu.Search) ? null : pages.Where((p, i) => (p.Label + " " + keywords[i]).Contains(menu.Search.Trim(), StringComparison.OrdinalIgnoreCase)).ToDictionary(p => p.Id, p => 1);
        string previous = pageId;
        SideMenu("bz", pages, ref pageId, menu, labels, hits);
        if (previous != pageId) { filter = ""; area = 0; }
        ImGui.SameLine();
        using var page = Page("bz." + pageId, pages.First(p => p.Id == pageId).Label, "v0.4.10");
        if (!page.Visible) return;
        switch (pageId)
        {
            case "automation":
                using (Card("빠른 설정")) Quick();
                using (Card("새 돌발 참여 조건"))
                {
                    SliderWidth("최대 진행률");
                    dirty |= ImGui.SliderInt("최대 진행률", ref settings.Limit, 0, 100, "%d%%");
                    SliderWidth("최소 남은 시간");
                    dirty |= ImGui.SliderInt("최소 남은 시간", ref settings.MinTime, 0, 600, "%d초");
                }
                break;
            case "movement":
                using (Card("경로 설정"))
                {
                    dirty |= ImGui.Checkbox(ControlLabel("이동 시 자동 탑승", "Mount"), ref settings.Mount);
                    if (settings.Mount)
                    {
                        MountPicker();
                        ImGui.TextDisabled("20m 이상 이동할 때 탑승합니다. 전투 중에는 타지 않습니다.");
                    }
                    SliderWidth("우회 반경");
                    dirty |= ImGui.SliderFloat("우회 반경", ref settings.Radius, 0, 35, "%.1f m");
                    ImGui.TextWrapped("돌발 진입과 하차 중에도 일반 몹의 이동 방향과 감지 범위를 확인합니다. 0으로 설정하면 우회를 끕니다.");
                }
                break;
            case "combat":
                using (Card("일반 교전 · RSR", true))
                {
                    bool manual = Switch("rotation", settings.Manual ? 0 : 1, "Manual", "Henched") == 0;
                    if (manual != settings.Manual) { settings.Manual = manual; dirty = true; }
                    ImGui.TextUnformatted("현재 돌발의 공격 가능한 적만 선택합니다. 긴급 교전은 Auto로 전환합니다.");
                    dirty |= ImGui.Checkbox(ControlLabel("보모리 상시 회피 및 전투 이동", "Dodge"), ref settings.Dodge);
                    dirty |= ImGui.Checkbox(ControlLabel("바위사역마 차단용으로 말참견과 비열한 기습 아끼기", "ReserveInterrupts"), ref settings.ReserveInterrupts);
                    if (settings.ReserveInterrupts)
                    {
                        ImGui.TextUnformatted("술사대대의 반격에서 말참견을 먼저 쓰고, 재사용 중이면 비열한 기습을 시도합니다.");
                        ImGui.TextDisabled(reserve.Status);
                    }
                    dirty |= ImGui.Checkbox(ControlLabel("체력이 낮을 때 단일 방어 요청", "Defense"), ref settings.Defense);
                    if (settings.Defense)
                    {
                        SliderWidth("남은 HP");
                        dirty |= ImGui.SliderInt("남은 HP", ref settings.DefenseHp, 10, 95, "%d%%");
                    }
                    ImGui.TextUnformatted("15초에 한 번, RSR에 3초간 단일 방어를 요청합니다. 실제 기술 사용은 직업과 RSR 설정에 따라 달라집니다.");
                }
                using (Card("현재 상태")) { CombatStatus(); ImGui.TextUnformatted($"RSR 요청 · {rotation.Active}"); }
                break;
            case "farm": DrawFarm(); break;
            case "ui":
                using (Card("메인 창"))
                {
                    dirty |= ImGui.Checkbox(ControlLabel("보즈야·자트노르 입장 시 메인 창 자동 열기", "OpenMainOnEntry"), ref settings.OpenConfigOnEntry);
                    CompactToggle();
                    dirty |= ImGui.Checkbox(ControlLabel("경로 및 모드 전환 횟수 표시", "ShowCounters"), ref settings.ShowCounters);
                }
                break;
            case "deps":
                using (Card("플러그인 연동"))
                {
                    if (ImGui.Button("연동 점검")) checkResult = services.Check(radius > 0) is { Length: > 0 } result ? "누락 · " + result : "필수 연동 확인 완료";
                    ImGui.TextUnformatted(checkResult);
                    ImGui.TextUnformatted("보모리 · " + (presets.Available ? "연결" : "미연결"));
                    ImGui.TextUnformatted("보모리 위험 위치 조회 · " + (presets.HasHints ? "지원" : "미지원"));
                    ImGui.TextUnformatted("RSR 단일 방어 요청 · " + (services.HasDefense ? "지원" : "미지원"));
                    ImGui.TextUnformatted("RSR 전투 종료 자동 해제 방지 · " + (services.HasOverrides ? "지원" : "미지원"));
                }
                break;
            default: DrawChoices(pageId == "ce"); break;
        }
    }
    void DrawFarm()
    {
        using (Card("소환할 교전 선택", true))
        {
            dirty |= ImGui.Checkbox(ControlLabel("돌발 대기 중 소환 몹 사냥", "farmEnabled"), ref settings.Farm);
            dirty |= ImGui.Checkbox(ControlLabel("일반 교전은 선택한 연계만 참여", "focusChain"), ref settings.FocusChain);
            ImGui.TextWrapped("활동 구역마다 하나씩 선택하세요. 긴급 교전 신청과 교전 제외 설정은 그대로 적용됩니다.");
            editZone = Switch("territory", editZone == 975 ? 1 : 0, "보즈야 남부전선", "자트노르 고원") == 0 ? 920u : 975u;
            area = Switch("area", area, "전체", "1구역", "2구역", "3구역");
            ImGui.SetNextItemWidth(-CardPadding);
            ImGui.InputTextWithHint("##farmSearch", "몹 또는 교전 이름 검색", ref filter, 100);
            foreach (var row in SummonChain.All)
            {
                if (row.Zone != editZone || (area != 0 && area != row.Area)) continue;
                var title = $"{row.Area}구역   {EnemyName(row)}";
                var steps = row.Fates.Select(id => "돌발 · " + ActivityName(id, false))
                    .Append("긴급 · " + ActivityName(row.Ce, true));
                if (row.FollowCe != 0) steps = steps.Append("긴급 · " + ActivityName(row.FollowCe, true));
                string path = string.Join(" → ", steps);
                if (!(title + " " + path).Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                ImGui.Separator();
                bool chosen = settings.FarmChains.Contains(row.Ce);
                if (ImGui.Checkbox(ControlLabel(title, $"farm{row.Ce}"), ref chosen))
                {
                    row.Select(settings.FarmChains, chosen);
                    dirty = true;
                }
                ImGui.TextWrapped(path);
                if (!chosen) continue;
                if (row.Fates.Any(settings.Blocked.Contains) || !settings.Ce || settings.BlockedCes.Contains(row.Ce)
                    || (row.FollowCe != 0 && settings.BlockedCes.Contains(row.FollowCe)))
                    ImGui.TextWrapped("이 연계에 자동 참가가 꺼진 교전이 있습니다.");
                if (settings.FarmSpots.TryGetValue(row.Ce, out var spot))
                {
                    float x = 21.5f + (spot.X - (row.Zone == 920 ? 127 : 0)) * 41 / 2048;
                    float y = 21.5f + (spot.Z - (row.Zone == 920 ? 424 : 0)) * 41 / 2048;
                    ImGui.TextWrapped($"저장한 사냥 지점 · X {x:F1}  Y {y:F1} · 반경 65m");
                    if (ImGui.Button($"지점 해제##clear{row.Ce}")) { settings.FarmSpots.Remove(row.Ce); dirty = true; }
                }
                else ImGui.TextWrapped("지점이 없으면 이번 실행 중 처음 본 대상 몹을 기준으로 사냥합니다.");
                if (client.TerritoryType == row.Zone && objects.LocalPlayer is { } me &&
                    ImGui.Button($"현재 위치를 사냥 지점으로 저장##save{row.Ce}"))
                {
                    settings.FarmSpots[row.Ce] = FarmSpot.At(me.Position);
                    dirty = true;
                }
            }
        }
    }
    string ActivityName(ushort id, bool isCe)
    {
        var name = isCe ? data.GetExcelSheet<Lumina.Excel.Sheets.DynamicEvent>().GetRowOrDefault(id)?.Name.ToString() :
            data.GetExcelSheet<Lumina.Excel.Sheets.Fate>().GetRowOrDefault(id)?.Name.ToString();
        return string.IsNullOrWhiteSpace(name) ? (isCe ? "긴급 교전" : "돌발") : name;
    }
    void Choice(Activity row, bool isCe)
    {
        var blocked = isCe ? settings.BlockedCes : settings.Blocked;
        bool enabled = !blocked.Contains(row.Id);
        if (ImGui.Checkbox(ControlLabel($"{row.Area}구역   {row.Name}  (#{row.Id})", $"act{row.Id}"), ref enabled))
            dirty |= Activities.Toggle(blocked, row.Id, enabled);
    }
    void DrawChoices(bool isCe)
    {
        var blocked = isCe ? settings.BlockedCes : settings.Blocked;
        using (Card("참여할 활동", true))
        {
            if (isCe)
            {
                dirty |= ImGui.Checkbox(ControlLabel("긴급 교전 자동 신청 및 입장", "Ce"), ref settings.Ce);
                ImGui.TextUnformatted("모집 즉시 신청하고 시작 10초 전부터 입장을 시도합니다.");
            }
            editZone = Switch("territory", editZone == 975 ? 1 : 0, "보즈야 남부전선", "자트노르 고원") == 0 ? 920u : 975u;
            area = Switch("area", area, "전체", "1구역", "2구역", "3구역");
            ImGui.SetNextItemWidth(-CardPadding); ImGui.InputTextWithHint("##search", "이름 또는 ID 검색", ref filter, 100);
            if (!catalog.TryGetValue((editZone, isCe), out var list))
                catalog[(editZone, isCe)] = list = Activities.Ids(editZone, isCe).Select(id => new Activity(id, isCe ? Sector.Ce(editZone, id) : Sector.Fate(editZone, id), ActivityName(id, isCe))).ToArray();
            var rows = list.Where(i => i.Matches(area, filter.Trim())).ToArray();
            if (ImGui.Button("목록 전체 선택")) dirty |= Activities.SetAll(blocked, rows, true);
            ContinueRow("목록 선택 해제"); if (ImGui.Button("목록 선택 해제")) dirty |= Activities.SetAll(blocked, rows, false);
            string count = $"{rows.Count(i => !blocked.Contains(i.Id))} / {rows.Length}";
            ContinueRow(count); ImGui.TextUnformatted(count);
            ImGui.Separator();
            foreach (var row in rows) Choice(row, isCe);
            if (rows.Length == 0) ImGui.TextDisabled("검색 결과 없음");
        }
    }
}
