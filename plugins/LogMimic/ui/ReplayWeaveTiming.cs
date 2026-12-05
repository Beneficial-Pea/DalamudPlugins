namespace Oracle.Services;

// Use the native request-to-unlock interval, not the temporary lock installed
// by UseAction before its ActionEffect arrives. This reads timing only; it
// never changes the game's animation lock or cooldown timers.
internal sealed class ReplayWeaveTiming
{
    public const float BaseLockSeconds = 0.6f;
    public const float DefaultLockSeconds = 0.7f;
    private readonly Dictionary<uint, float> _observed = [];
    private float _extraDelay = DefaultLockSeconds - BaseLockSeconds;

    public float Expected(uint actionId) => _observed.GetValueOrDefault(actionId, BaseLockSeconds) + _extraDelay;
    public float ItemLockSeconds => 1.1f + _extraDelay;

    public void Confirm(ReplayActionFeedback request, ReplayConfirmedUse confirmation)
    {
        // Subtract a known native queue wait so routinely queued instant GCDs
        // keep refreshing latency even when an older spike has deferred weaves.
        // Casts and queues with unknown/invalid wait are not instant samples.
        if (!request.ConfirmedAt.HasValue || request.ConfirmTick != confirmation.ReceivedAt
            || request.ActionId != confirmation.ActionId || request.CastSeconds > 0.001f
            || !float.IsFinite(request.CastSeconds) || request.CastSeconds < 0
            || confirmation.Sequence == 0 || confirmation.ReceivedAt < request.RequestTick
            || !float.IsFinite(confirmation.AnimationLock) || confirmation.AnimationLock < 0) return;
        var queueWait = request.NativeQueued ? request.QueueDelaySeconds : 0;
        if (request.NativeQueued && (!float.IsFinite(queueWait) || queueWait <= 0 || queueWait > 0.5f)) return;
        var delay = (confirmation.ReceivedAt - request.RequestTick) / 1000f - queueWait;
        if (delay < -0.02f) return;
        var total = Math.Max(0, delay) + confirmation.AnimationLock;
        if (!float.IsFinite(total) || total <= 0 || total > 2.5f) return;
        var nativeLock = Math.Max(BaseLockSeconds, confirmation.AnimationLock);
        var previous = _observed.GetValueOrDefault(request.ActionId, nativeLock);
        // React immediately to a longer lock; shorten conservatively so one
        // unusually fast acknowledgement cannot authorize a clipping weave.
        _observed[request.ActionId] = Math.Max(nativeLock, previous * 0.8f + nativeLock * 0.2f);
        if (confirmation.AnimationLock is >= 0.5f and <= 0.7f)
        {
            var extra = Math.Max(0, total - nativeLock);
            _extraDelay = Math.Max(extra, _extraDelay * 0.8f + extra * 0.2f);
        }
    }
}
