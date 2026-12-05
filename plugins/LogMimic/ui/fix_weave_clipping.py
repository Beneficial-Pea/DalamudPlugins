"""Measure the real request-to-unlock interval before authorizing a weave."""
import shutil


def apply(root, assets):
    for name in ['ReplayWeaveTiming.cs', 'LogMimicService.WeaveTiming.cs']:
        shutil.copyfile(assets / name, root / 'Oracle/Services' / name)

    def rep(path, old, new):
        p = root / path
        source = p.read_text(encoding='utf-8')
        if source.count(old) != 1:
            raise RuntimeError(f'Weave timing anchor {path}: {old[:90]} ({source.count(old)})')
        p.write_text(source.replace(old, new), encoding='utf-8')

    adaptive = 'Oracle/Services/LogMimicService.Adaptive.cs'
    rep(adaptive, '    private readonly Dictionary<uint, float> _observedLocks = [];\n', '')
    rep(adaptive, '        return _observedLocks.GetValueOrDefault(adjusted, 0.6f);',
        '        return _weaveTiming.Expected(adjusted != 0 ? adjusted : actionId);')
    svc = 'Oracle/Services/LogMimicService.cs'
    rep(svc, '    private void OnActionUsed(uint actionId, uint sourceSequence) => _received.Enqueue(actionId, sourceSequence);',
        '''    private void OnActionUsed(uint actionId, uint sourceSequence)
    {
        // ActionEffectReceiveHub calls subscribers after the native handler,
        // so this is the game's confirmed lock, not UseAction's initial lock.
        var manager = ActionManager.Instance();
        _received.Enqueue(actionId, sourceSequence, Environment.TickCount64,
            manager == null ? float.NaN : manager->AnimationLock);
    }''')
    rep(svc, '        while (_received.TryDequeue(out var used))\n        {',
        '''        while (_received.TryDequeueUse(out var received))
        {
            var used = received.ActionId;
            var confirmedAt = received.ReceivedAt != 0 ? received.ReceivedAt : Environment.TickCount64;''')
    for expr, clock, spaces in [('pending.Id', 'UtilityElapsed', 20),
                                 ('step.CueId', '_engine.ElapsedSeconds', 20),
                                 ('_main[_mainIndex].Id', '_engine.ElapsedSeconds', 16)]:
        indent = ' ' * spaces
        rep(svc, f'{indent}Feedback.Confirmed({expr}, used, {clock}, Environment.TickCount64);',
            f'{indent}Feedback.Confirmed({expr}, used, {clock}, confirmedAt);\n'
            f'{indent}ObserveConfirmedWeave({expr}, received);')
    rep(svc, '            if (manager->AnimationLock > 0) _observedLocks[actionId] = manager->AnimationLock;\n', '')
    rep(svc, '                independent ? UtilityElapsed : _engine.ElapsedSeconds, now);',
        '''                independent ? UtilityElapsed : _engine.ElapsedSeconds, now,
                nativeQueued: manager->ActionQueued && manager->QueuedActionId == actionId,
                castSeconds: ActionManager.GetAdjustedCastTime(ActionType.Action, actionId) / 1000f,
                queueDelaySeconds: Math.Max(beforeWindow.GcdRemaining, Math.Max(beforeWindow.CastRemaining, beforeWindow.AnimationLock)));''')
    rep('Oracle/Services/LogMimicService.Potions.cs', 'window.CanWeave(noMoreGcd, 1.1f)',
        'window.CanWeave(noMoreGcd, _weaveTiming.ItemLockSeconds)')
    print('Applied confirmed native lock observations, latency-aware weave budgets and exact acknowledgement timing.')
