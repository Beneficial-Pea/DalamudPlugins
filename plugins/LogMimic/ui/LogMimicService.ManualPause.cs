using FFXIVClientStructs.FFXIV.Client.Game;

namespace Oracle.Services;

internal sealed unsafe partial class LogMimicService
{
    private readonly ReplayManualPause<UpcomingCue> _manualPause = new();
    private float UtilityElapsed => _manualPause.Elapsed(_engine.EncounterElapsedSeconds);

    private void UpdateManualPause(bool pause)
    {
        if (_manualPause.IsPaused == pause) return;
        _timelineSnapshot = null;
        if (pause)
        {
            var upcoming = GetReplayUpcoming();
            _manualPause.Pause(_engine.EncounterElapsedSeconds, upcoming);
            CancelUnsentReplayForPause();
        }
        else _manualPause.Resume(_engine.EncounterElapsedSeconds);
    }

    private void CancelUnsentReplayForPause()
    {
        if (_queuedReplay is not { } request) return;
        var manager = ActionManager.Instance();
        if (manager == null || !ReplayQueuedTargetRecovery.CanCancelForPause(request, ReplayNativeTiming.Read(manager))) return;
        manager->ActionQueued = false;
        RetryUnsentCue(request.CueId);
    }
}
