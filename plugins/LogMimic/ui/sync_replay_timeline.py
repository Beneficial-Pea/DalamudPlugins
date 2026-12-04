"""Drive live action overlays from replay progress and reserve ready GCD input."""
import shutil


def apply(root, assets):
    for name in ['ReplayTimelineProjection.cs', 'LogMimicService.Timeline.cs']:
        shutil.copyfile(assets / name, root / 'Oracle/Services' / name)

    def rep(path, old, new):
        p = root / path
        source = p.read_text(encoding='utf-8')
        if source.count(old) != 1:
            raise RuntimeError(f'Timeline sync anchor {path}: {old[:90]} ({source.count(old)})')
        p.write_text(source.replace(old, new), encoding='utf-8')

    engine = 'Oracle/Services/TimelineEngine.cs'
    rep(engine, '    public float RemainingSeconds { get; init; }',
        '    public uint DisplayActionId { get; init; }\n    public uint ActionId => DisplayActionId != 0 ? DisplayActionId : Cue.ActionId;\n    public float RemainingSeconds { get; init; }')
    rep(engine, '    public Func<uint, bool>? ReplayOwnsConfirmation { get; set; }',
        '    public Func<IReadOnlyDictionary<string, UpcomingCue?>?>? ReplayUpcoming { get; set; }\n    public Func<uint, bool>? ReplayOwnsConfirmation { get; set; }')
    rep(engine, '''        var list = new List<UpcomingCue>();

        foreach (var cue in _activeDoc.Cues)
        {
            if (_completedCueIds.Contains(cue.Id))''', '''        var list = new List<UpcomingCue>();
        var replay = _running && !_previewMode ? ReplayUpcoming?.Invoke() : null;

        foreach (var cue in _activeDoc.Cues)
        {
            // Replay acknowledgements, rather than elapsed FFLogs timestamps,
            // decide whether an adaptive action is still waiting on screen.
            if (replay != null && replay.TryGetValue(cue.Id, out var live))
            {
                if (live != null && live.RemainingSeconds <= lookaheadSeconds) list.Add(live);
                continue;
            }
            if (_completedCueIds.Contains(cue.Id))''')
    rep(engine, '        return list.OrderBy(u => u.IsHighlighting ? -1000f : u.RemainingSeconds).ToList();',
        '''        return replay != null
            ? list.OrderBy(u => u.RemainingSeconds).ToList()
            : list.OrderBy(u => u.IsHighlighting ? -1000f : u.RemainingSeconds).ToList();''')
    svc = 'Oracle/Services/LogMimicService.cs'
    rep(svc, '        _engine.ReplayOwnsConfirmation = OwnsReplayConfirmation;',
        '        _engine.ReplayOwnsConfirmation = OwnsReplayConfirmation;\n        _engine.ReplayUpcoming = GetReplayUpcoming;')
    rep(svc, '        _engine.ReplayOwnsConfirmation = null;',
        '        _engine.ReplayOwnsConfirmation = null;\n        _engine.ReplayUpcoming = null;')
    rep('Oracle/Services/LogMimicService.Readiness.cs', '            _lastReplayTick = Environment.TickCount64;',
        '            _timelineSnapshot = null;\n            _lastReplayTick = Environment.TickCount64;')

    adaptive = 'Oracle/Services/LogMimicService.Adaptive.cs'
    rep(adaptive, '            if (canTry)\n', '''            if (!ReplayNativeTiming.IsGcd(cue.ActionId) && window.CanQueueGcd
                && _adaptive.NextGcd != null && !_clockHold.BlockMainActions) canTry = false;
            if (canTry)
''')
    rep(adaptive, '        var reason = string.Empty;',
        '        var reason = string.Empty;\n        var needsPreparation = false;')
    rep(adaptive, '            var sent = Attempt(cue, now, false, out var skippedUnavailable);',
        '''            var sent = Attempt(cue, now, false, out var skippedUnavailable);
            if (step.IsGcd) needsPreparation = !sent && Feedback.LastGameStatus == ReplayActionCondition.RequirementNotMet;''')
    rep(adaptive, '            if (!sent) { reason = _state; return new(false, TargetBlocked: _adaptiveTargetBlocked); }',
        '            if (!sent) { reason = _state; return new(false, TargetBlocked: _adaptiveTargetBlocked, NeedsPreparation: needsPreparation); }')
    rep(adaptive, '        if (_pendingIndependentId == null && window.GcdRemaining <= 0.001f && window.CanWeave(true))',
        '''        if (_pendingIndependentId == null && window.GcdRemaining <= 0.001f && window.CanWeave(true)
            && (_adaptive.NextGcd == null || _clockHold.BlockMainActions || needsPreparation))''')
    # Use an adjusted requested action for the brief native-confirmation wait.
    for path in ['Oracle/UI/CueOverlayWindow.cs', 'Oracle/UI/MajorOverlayWindow.cs',
                 'Oracle/Services/HotbarHighlightService.cs']:
        p = root / path
        source = p.read_text(encoding='utf-8')
        if 'item.Cue.ActionId' not in source:
            raise RuntimeError(f'Missing overlay action binding in {path}')
        p.write_text(source.replace('item.Cue.ActionId', 'item.ActionId'), encoding='utf-8')
    print('Applied live replay timeline projection and ready-GCD priority across both ability lanes.')
