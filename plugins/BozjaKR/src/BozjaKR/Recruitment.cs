using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
namespace BozjaKR;

unsafe sealed class Recruitment(IGameGui gui)
{
    public string Info = "";
    long next, until;
    string name = "";
    Request lastRequest;
    Requests requests = new();
    public void Reset() { next = until = 0; Info = name = ""; lastRequest = Request.None; requests = new(); }
    public static bool Confirm(IGameGui gui, Func<string, bool> matches)
    {
        var box = gui.GetAddonByName<AddonSelectYesno>("SelectYesno");
        if (box == null || !box->IsVisible || box->PromptText == null || box->YesButton == null || !box->YesButton->IsEnabled) return false;
        if (!matches(box->PromptText->NodeText.ToString())) return false;
        box->FireCallbackInt(0);
        return true;
    }

    public bool Poll(uint map, long now)
    {
        if (now < until)
        {
            if (Confirm(gui, s => Requests.Matches(s, name, lastRequest))) until = 0;
            if (lastRequest == Request.Enter) return true;
        }
        var agent = AgentMycBattleAreaInfo.Instance();
        if (agent == null) return false;
        var data = agent->MycDynamicEventData;
        if (data == null || data->Count == 0)
        {
            Info = "모집 대기";
            var c = DynamicEventContainer.GetInstance();
            if (c != null && now >= next)
            {
                foreach (ref var ev in c->Events)
                    if (ev.State == DynamicEventState.Register && Rules.Regular(map, ev.DynamicEventId))
                    {
                        agent->Show();
                        next = now + 1000;
                        break;
                    }
            }
            return false;
        }
        if (data->Count != 1) { Info = "복수 모집 확인 필요"; return false; }
        ref var e = ref data->Array[0];
        if (!Rules.Regular(map, e.Id)) { Info = "공략전 또는 일기토 제외"; return false; }
        var seconds = e.TimeLeft;
        var events = DynamicEventContainer.GetInstance();
        if (events != null && e.State == MycDynamicEventState.Commence)
        {
            foreach (ref var ev in events->Events)
                if (ev.DynamicEventId == e.Id && ev.State == DynamicEventState.Warmup && ev.StartTimestamp > 0)
                {
                    var delta = ev.StartTimestamp - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    if (delta is > 0 and <= 180 && (seconds == 0 || seconds > 180)) seconds = (uint)delta;
                }
        }
        bool join = e.State == MycDynamicEventState.Commence && Rules.Enter(seconds);
        Info = $"{e.Name.ToString()} · {e.State} · {seconds}초";
        if (!join && e.State != MycDynamicEventState.Register) return false;
        var request = requests.Decide(map, data->Count, e.Id, e.State == MycDynamicEventState.Register, e.State == MycDynamicEventState.Commence, seconds, now);
        if (request == Request.None || now < next) return join;
        var dialog = gui.GetAddonByName<AddonSelectYesno>("SelectYesno");
        if (dialog != null && dialog->IsVisible) return join;
        var units = RaptureAtkUnitManager.Instance();
        if (units == null) return join;
        var window = units->GetAddonById((ushort)agent->GetAddonId());
        if (window == null || !window->IsVisible) { agent->Show(); next = now + 350; return join; }
        AtkResNode* picked = null;
        for (int i = 0; i < window->UldManager.NodeListCount; i++)
        {
            var n = window->UldManager.NodeList[i];
            if (n == null || !n->IsVisible()) continue;
            var b = n->GetAsAtkComponentButton();
            if (b == null || !b->IsEnabled || b->ButtonTextNode == null) continue;
            var text = b->ButtonTextNode->NodeText.ToString().Replace(" ", "").Trim();
            if (!(join ? text is "입장" or "참가" or "돌입" or "이동" or "Commence" :
                text is "참가신청" or "신청" or "등록" or "Register")) continue;
            if (picked != null) { Info += " · 버튼 확인 필요"; return join; }
            picked = n;
        }
        if (picked == null) { Info += " · 버튼 대기"; return join; }
        name = e.Name.ToString();
        lastRequest = request; requests.Sent(e.Id, request, now);
        until = now + 2200; next = now + 250;
        AtkEventDispatcher.Event click = default;
        click.State.EventType = AtkEventType.ButtonClick;
        picked->DispatchEvent(&click);
        return join;
    }
}
