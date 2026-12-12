using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
namespace BozjaKR;

unsafe sealed class Recruitment(IGameGui gui)
{
    public string Info = "";
    public bool Pending => selected != 0 || Imminent;
    public bool Imminent { get; private set; }
    long next, until;
    string name = "";
    Request lastRequest;
    Requests requests = new();
    public void Reset() { next = until = missingSince = 0; selected = 0; Imminent = false; Info = name = ""; lastRequest = Request.None; requests = new(); }
    public static bool Confirm(IGameGui gui, Func<string, bool> matches)
    {
        var box = gui.GetAddonByName<AddonSelectYesno>("SelectYesno");
        if (box == null || !box->IsVisible || box->PromptText == null || box->YesButton == null || !box->YesButton->IsEnabled) return false;
        if (!matches(box->PromptText->NodeText.ToString())) return false;
        box->FireCallbackInt(0);
        return true;
    }

    ushort selected;
    long missingSince;
    static void Collect(AtkUldManager* manager, nint group, List<Widget> labels, List<Widget> buttons, HashSet<nint> visited, int depth = 0)
    {
        if (depth > 5 || manager == null || manager->NodeList == null || manager->NodeListCount > 1024) return;
        for (int i = 0; i < manager->NodeListCount && visited.Count < 1024; i++)
        {
            var node = manager->NodeList[i];
            if (node == null || !visited.Add((nint)node) || !node->IsVisible()) continue;
            nint parent = group != 0 ? group : (nint)node->ParentNode;
            var text = node->GetAsAtkTextNode();
            if (text != null) { labels.Add(new(text->NodeText.ToString(), (nint)node, parent)); continue; }
            var component = node->GetAsAtkComponentNode();
            if (component == null || component->Component == null) continue;
            var button = node->GetAsAtkComponentButton();
            if (button != null)
            {
                if (button->IsEnabled && button->ButtonTextNode != null)
                    buttons.Add(new(button->ButtonTextNode->NodeText.ToString(), (nint)node, parent));
                continue;
            }
            Collect(&component->Component->UldManager, (nint)node, labels, buttons, visited, depth + 1);
        }
    }
    static bool Click(AtkResNode* node)
    {
        var ev = node->AtkEventManager.Event;
        for (int i = 0; i < 24 && ev != null; i++, ev = ev->NextEvent)
        {
            if (ev->State.EventType is not (AtkEventType.MouseClick or AtkEventType.ButtonClick)) continue;
            AtkEventDispatcher.Event click = default;
            click.State.EventType = ev->State.EventType;
            node->DispatchEvent(&click);
            return true;
        }
        return false;
    }
    public bool Poll(uint map, long now, IReadOnlySet<ushort> blocked, SummonChain? farm = null)
    {
        if (selected != 0 && blocked.Contains(selected)) Reset();
        Imminent = false;
        if (now < until)
        {
            if (Confirm(gui, s => Requests.Matches(s, name, lastRequest))) until = 0;
            if (lastRequest == Request.Enter) return true;
        }
        var agent = AgentMycBattleAreaInfo.Instance();
        if (agent == null) { Info = "모집창 대기"; return false; }
        var events = DynamicEventContainer.GetInstance();
        bool active = false;
        Dictionary<ushort, uint> timers = [];
        if (events != null)
        {
            foreach (ref var ev in events->Events)
            {
                if (!FarmMode.Allows(farm, true, ev.DynamicEventId, true) || blocked.Contains(ev.DynamicEventId) || !Rules.Regular(map, ev.DynamicEventId) || ev.State is not (DynamicEventState.Register or DynamicEventState.Warmup)) continue;
                active = true;
                if (ev.State == DynamicEventState.Warmup)
                {
                    var remaining = ev.StartTimestamp - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    timers[ev.DynamicEventId] = remaining is > 0 and <= 180 ? (uint)remaining : ev.SecondsLeft;
                }
            }
        }
        List<Offer> rows = [];
        var data = agent->MycDynamicEventData;
        if (data != null && data->Count is > 0 and <= 3)
        {
            foreach (ref var row in data->Array)
            {
                if (row.Id == 0 || row.State == MycDynamicEventState.None) continue;
                uint seconds = row.TimeLeft;
                if (seconds is 0 or > 180 && timers.TryGetValue(row.Id, out var fallback)) seconds = fallback;
                rows.Add(new(row.Id, row.Name.ToString(), row.State == MycDynamicEventState.Register,
                    row.State == MycDynamicEventState.Commence, seconds));
            }
            if (rows.Count != data->Count) rows.Clear();
        }
        var chosen = RecruitmentPlan.Choose(map, rows, selected, blocked, farm);
        if (chosen.Id == 0)
        {
            if (missingSince == 0) missingSince = now;
            if (now - missingSince > 5000) selected = 0;
            Info = active ? "모집 정보 확인 중" : "모집 대기";
            if (active && now >= next)
            {
                var ui = RaptureAtkUnitManager.Instance();
                var existing = ui == null ? null : ui->GetAddonById((ushort)agent->GetAddonId());
                if (existing == null || !existing->IsVisible) agent->Show();
                next = now + 500;
            }
            return false;
        }
        missingSince = 0;
        bool join = chosen.Enter && Rules.Enter(chosen.Seconds);
        Imminent = chosen.Enter && chosen.Seconds <= 20;
        string phase = chosen.Enter ? "입장 대기" : chosen.Id == selected ? "신청 확인 중" : "모집";
        Info = $"{chosen.Name} · {phase} · {chosen.Seconds}초";
        if (!join && !chosen.Register) return false;
        var action = requests.Decide(map, rows.Count, chosen.Id, chosen.Register, chosen.Enter, chosen.Seconds, now);
        if (now < next || action == Request.None) return join && lastRequest == Request.Enter && now < until;
        var dialog = gui.GetAddonByName<AddonSelectYesno>("SelectYesno");
        if (dialog != null && dialog->IsVisible) return false;
        var units = RaptureAtkUnitManager.Instance();
        if (units == null) return false;
        var window = units->GetAddonById((ushort)agent->GetAddonId());
        if (window == null || !window->IsVisible) { agent->Show(); next = now + 300; return false; }
        List<Widget> labels = [], buttons = [];
        Collect(&window->UldManager, 0, labels, buttons, []);
        nint node = RecruitmentPlan.Pick(action, chosen, rows, labels, buttons);
        if (node == 0 || !Click((AtkResNode*)node))
        {
            Info += " · 버튼 확인 필요";
            next = now + 350; return false;
        }
        name = chosen.Name;
        selected = chosen.Id;
        lastRequest = action;
        requests.Sent(selected, action, now);
        next = now + 250; until = now + 2200;
        Info = join ? "입장 요청 · " + name : "참가 신청 요청 · " + name;
        return join;
    }
}
