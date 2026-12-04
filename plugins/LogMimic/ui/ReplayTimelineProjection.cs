namespace Oracle.Services;

internal readonly record struct ReplayTimelinePoint(string CueId, float RemainingSeconds, uint PendingActionId = 0);
internal readonly record struct ReplayTimelineTiming(float GcdSeconds, float CastSeconds = 0, float LockSeconds = 0.6f);

// A forecast of the unconsumed replay queue, not a second clock or action
// scheduler. Only real acknowledgements/skips in ReplayAdaptiveQueue remove a
// row. Original FFLogs timestamps cannot expire a still-waiting action here.
internal static class ReplayTimelineProjection
{
    public static IReadOnlyList<ReplayTimelinePoint> Build(ReplayAdaptiveQueue queue, ReplayNativeWindow window,
        Func<ReplayAdaptiveStep, ReplayTimelineTiming> timing, float startDelay = 0, int limit = 128)
    {
        static float Valid(float value, float fallback = 0) => float.IsFinite(value) && value >= 0 ? value : fallback;
        var delay = Valid(startDelay);
        var gcds = queue.RemainingGcds.Take(limit).ToArray();
        var abilities = queue.RemainingOgcds.Take(limit).ToList();
        var rows = new List<ReplayTimelinePoint>();
        var completed = queue.CompletedGcdCount;
        var gcdAt = Math.Max(delay, Math.Max(Valid(window.GcdRemaining),
            Math.Max(Valid(window.CastRemaining), Valid(window.AnimationLock))));
        var abilityAt = Math.Max(delay, Math.Max(Valid(window.CastRemaining), Valid(window.AnimationLock)));
        if (queue.PendingOgcd is { } pendingAbility)
        {
            rows.Add(new(pendingAbility.Step.CueId, delay, pendingAbility.ActualActionId));
            abilities.RemoveAll(s => s.CueId == pendingAbility.Step.CueId);
            abilityAt = Math.Max(abilityAt, delay + Valid(timing(pendingAbility.Step).LockSeconds, 0.6f));
        }

        void ShowAbility(ReplayAdaptiveStep step)
        {
            rows.Add(new(step.CueId, abilityAt));
            abilityAt += Valid(timing(step).LockSeconds, 0.6f);
            abilities.Remove(step);
        }

        foreach (var step in gcds)
        {
            var pending = queue.PendingGcd?.Step.CueId == step.CueId ? queue.PendingGcd : null;
            var current = timing(step);
            // Leading buffs are the only ordinary abilities that precede a
            // ready opening GCD. Older weaves carry over into a safe window.
            if (completed == 0 && pending == null)
                foreach (var leading in abilities.Where(s => s.GcdBefore == 0).ToArray()) ShowAbility(leading);
            if (completed == 0 && pending == null) gcdAt = Math.Max(gcdAt, abilityAt);
            if (pending == null)
            {
                foreach (var ability in abilities.Where(s => s.GcdBefore <= completed).ToArray())
                {
                    var lockSeconds = Valid(timing(ability).LockSeconds, 0.6f);
                    if (abilityAt + lockSeconds + 0.1f > gcdAt) continue;
                    ShowAbility(ability);
                }
            }

            var alreadyStarted = pending != null && (!window.ActionQueued || window.QueuedActionId != pending.ActualActionId);
            var shownAt = alreadyStarted ? delay : gcdAt;
            rows.Add(new(step.CueId, shownAt, pending?.ActualActionId ?? 0));
            var duration = Math.Max(Valid(current.GcdSeconds, 2.5f), Valid(current.CastSeconds));
            duration = Math.Max(0.1f, duration);
            if (alreadyStarted)
            {
                // While the server acknowledgement is in flight, the live
                // recast already describes the *following* GCD's input window.
                gcdAt = Math.Max(gcdAt, delay + 0.1f);
            }
            else gcdAt += duration;
            abilityAt = Math.Max(abilityAt, shownAt + Math.Max(Valid(current.LockSeconds, 0.6f), Valid(current.CastSeconds)));
            completed++;
        }
        // After the final GCD, remaining released abilities may use idle input.
        foreach (var ability in abilities.Where(s => s.GcdBefore <= completed).ToArray()) ShowAbility(ability);
        return rows.OrderBy(s => s.RemainingSeconds).Take(limit).ToArray();
    }
}
