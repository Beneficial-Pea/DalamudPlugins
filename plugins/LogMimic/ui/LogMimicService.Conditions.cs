using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace Oracle.Services;

internal sealed unsafe partial class LogMimicService
{
    private readonly ReplayActionCondition _conditionWait = new();
    private bool _skippedCondition;
    public string LastConditionSkip { get; private set; } = string.Empty;

    private static string? AttackTargetBlockReason(uint actionId, IGameObject target, bool includeRangeAdvice = false)
    {
        if (!ReplayNativeTiming.Traits(actionId).Hostile) return null;
        var player = PluginServices.ObjectTable.LocalPlayer;
        if (player == null) return I18n.Get("adaptive.player_wait");
        if (!ActionManager.CanUseActionOnTarget(actionId, (GameObject*)target.Address))
            return I18n.Format("manual_target.unusable", target.Name.TextValue);
        // The auxiliary range/LoS query can disagree with normal hotbar use
        // (reported Enuo code 565). Let UseAction enforce the game's range;
        // consult this query only to explain a real rejected request.
        if (!includeRangeAdvice) return null;
        var range = ActionManager.GetActionInRangeOrLoS(actionId, (GameObject*)player.Address, (GameObject*)target.Address);
        return range == 0 ? null : I18n.Format("manual_target.range", ActionLookup.GetName(actionId), target.Name.TextValue, range);
    }
}
