namespace Oracle.Services;

internal sealed unsafe partial class LogMimicService
{
    private readonly ReplayWeaveTiming _weaveTiming = new();

    private void ObserveConfirmedWeave(string cueId, ReplayConfirmedUse use)
    {
        if (Feedback.LastConfirmed is { } confirmed && confirmed.CueId == cueId)
            _weaveTiming.Confirm(confirmed, use);
    }
}
