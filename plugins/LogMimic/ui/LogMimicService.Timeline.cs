using FFXIVClientStructs.FFXIV.Client.Game;
using Oracle.Models;

namespace Oracle.Services;

internal sealed unsafe partial class LogMimicService
{
    private long _timelineSnapshotAt;
    private IReadOnlyDictionary<string, UpcomingCue?>? _timelineSnapshot;

    private IReadOnlyDictionary<string, UpcomingCue?>? GetReplayUpcoming()
    {
        if (!_adaptiveMode || _adaptive == null || !ReferenceEquals(_doc, _engine.ActiveDocument)
            || !_engine.IsRunning || _engine.IsPreview) return null;
        if (_manualPause.IsPaused && _manualPause.Upcoming is { } frozen) return frozen;
        var now = Environment.TickCount64;
        if (_timelineSnapshot != null && now - _timelineSnapshotAt is >= 0 and < 16) return _timelineSnapshot;
        var manager = ActionManager.Instance();
        if (manager == null) return null;
        var window = ReadReplayWindow(manager);
        var delay = Math.Max(0, Math.Max(-_engine.ElapsedSeconds, (_phaseSession?.ReadyAt ?? 0) - _engine.ElapsedSeconds));
        var defaultGcd = ActionManager.GetAdjustedRecastTime(ActionType.Action, 7411) / 1000f;
        var timings = new Dictionary<uint, ReplayTimelineTiming>();
        ReplayTimelineTiming Timing(ReplayAdaptiveStep step)
        {
            if (timings.TryGetValue(step.ActionId, out var cached)) return cached;
            var id = manager->GetAdjustedActionId(step.ActionId);
            if (id == 0) id = step.ActionId;
            // Drill and other personal cooldowns are not the shared GCD length.
            var gcd = ReplayCooldownPolicy.PersonalGroup(ReplayNativeTiming.Traits(id)) == 0
                ? ActionManager.GetAdjustedRecastTime(ActionType.Action, id) / 1000f : defaultGcd;
            return timings[step.ActionId] = new(gcd > 0 && float.IsFinite(gcd) ? gcd : 2.5f,
                ActionManager.GetAdjustedCastTime(ActionType.Action, id) / 1000f, ExpectedLock(id));
        }
        // A present key with a null value hides consumed, excluded and closed
        // phase rows even if Oracle's original timestamp has not arrived yet.
        var rows = _doc!.Cues.Where(c => c.Kind == TimelineCueKind.Action
            && ReplayPotionPolicy.IsSkill(c.ActionId) && Scheduled(c) >= 0)
            .GroupBy(c => c.Id).ToDictionary(g => g.Key, _ => (UpcomingCue?)null);
        foreach (var point in ReplayTimelineProjection.Build(_adaptive, window, Timing, delay))
        {
            if (!_adaptiveCues.TryGetValue(point.CueId, out var cue)) continue;
            rows[cue.Id] = MakeUpcoming(cue, point.RemainingSeconds, point.PendingActionId);
        }
        foreach (var cue in _independent)
        {
            if (_independentDone.Contains(cue.Id)) continue;
            var remaining = Scheduled(cue) - UtilityElapsed;
            if (remaining < -5 && _pendingIndependentId != cue.Id) continue;
            rows[cue.Id] = MakeUpcoming(cue, Math.Max(0, remaining));
        }
        _timelineSnapshotAt = now;
        _manualPause.CaptureUpcoming(rows);
        return _timelineSnapshot = rows;
    }

    private static UpcomingCue MakeUpcoming(TimelineCue cue, float remaining, uint pendingActionId = 0) => new()
    {
        Cue = cue,
        DisplayActionId = pendingActionId,
        RemainingSeconds = remaining,
        IsHighlighting = remaining >= 0 && remaining <= C.ActionHighlightBeforeSeconds,
    };
}
