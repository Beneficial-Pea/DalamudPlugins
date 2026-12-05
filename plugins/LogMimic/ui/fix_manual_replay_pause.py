"""Pause all replay views/timers on manual OFF; retain real encounter time."""
import shutil


def apply(root, assets):
    for name in ['ReplayManualPause.cs', 'LogMimicService.ManualPause.cs']:
        shutil.copyfile(assets / name, root / 'Oracle/Services' / name)

    def rep(path, old, new):
        p = root / path
        source = p.read_text(encoding='utf-8')
        if source.count(old) != 1:
            raise RuntimeError(f'Manual pause anchor {path}: {old[:90]} ({source.count(old)})')
        p.write_text(source.replace(old, new), encoding='utf-8')

    svc = 'Oracle/Services/LogMimicService.cs'
    rep(svc, '        _engine.ReplayUpcoming = GetReplayUpcoming;',
        '        _engine.ReplayUpcoming = GetReplayUpcoming;\n        _engine.ReplayIsManuallyPaused = () => _manualPause.IsPaused;')
    rep(svc, '        _engine.ReplayUpcoming = null;',
        '        _engine.ReplayUpcoming = null;\n        _engine.ReplayIsManuallyPaused = null;')
    rep(svc, '        _clockHold = default;\n        _conditionWait.Reset();',
        '        _clockHold = default;\n        _manualPause.Reset();\n        _timelineSnapshot = null;\n        _conditionWait.Reset();')
    # Button, DTR and command all share these transitions. Apply the hold in
    # the click handler itself, before another UI draw or framework update.
    rep(svc, '                _suspended = false;\n                Message(I18n.Get("replay.on"));',
        '                _suspended = false;\n                _engine.SetReplayTimelineHeld(WantsTimelineHold());\n                Message(I18n.Get("replay.on"));')
    rep(svc, '                _suspended = true;\n                Message(I18n.Get("replay.off"));',
        '                _suspended = true;\n                _engine.SetReplayTimelineHeld(WantsTimelineHold());\n                Message(I18n.Get("replay.off"));')
    # A real in-flight acknowledgement can complete exactly its frozen row.
    for expression in ['pending.Id', 'step.CueId', '_main[_mainIndex].Id']:
        old = f'                    _engine.CompleteConfirmedReplayCue({expression});' if expression != '_main[_mainIndex].Id' else f'                _engine.CompleteConfirmedReplayCue({expression});'
        indent = old[:len(old)-len(old.lstrip())]
        rep(svc, old, old+f'\n{indent}_manualPause.Complete({expression});')

    hold = 'Oracle/Services/LogMimicService.ClockHold.cs'
    manual = '''        var manuallyPaused = _suspended && (!C.ReplayAutoStartOnCountdown || !_engine.IsCountdownSession
            || _autoStart.IsHandled(_engine.CountdownSequence));'''
    rep(hold, manual+'\n', '')
    rep(hold, '''        var eligible = _doc is { ReplayEnabled: true, ReplayPhaseMode: ReplayPhaseMode.ContinueSequence }
            && ReferenceEquals(_doc,_engine.ActiveDocument) && _engine.IsRunning && !_engine.IsPreview;''',
        '''        var activeReplay = _doc is { ReplayEnabled: true }
            && ReferenceEquals(_doc,_engine.ActiveDocument) && _engine.IsRunning && !_engine.IsPreview;
'''+manual+'''
        UpdateManualPause(activeReplay && manuallyPaused && ReplayStartGate.CanExecuteAt(_engine.ElapsedSeconds));
        var eligible = ReplayClockHoldPolicy.EligibleForHold(activeReplay,
            _doc?.ReplayPhaseMode == ReplayPhaseMode.ContinueSequence, manuallyPaused);''')

    # This clock excludes explicit OFF intervals only. It still advances during
    # targetless downtime, preserving timed Reassemble and other preparations.
    for name, expected in [('LogMimicService.cs', 4), ('LogMimicService.Adaptive.cs', 3),
                           ('LogMimicService.Potions.cs', 1)]:
        p = root / 'Oracle/Services' / name
        source = p.read_text(encoding='utf-8')
        if source.count('_engine.EncounterElapsedSeconds') != expected:
            raise RuntimeError(f'Unexpected encounter clock references in {name}')
        p.write_text(source.replace('_engine.EncounterElapsedSeconds', 'UtilityElapsed'), encoding='utf-8')

    engine = 'Oracle/Services/TimelineEngine.cs'
    rep(engine, '    public Func<bool>? ReplayShouldHoldClock { get; set; }',
        '    public Func<bool>? ReplayShouldHoldClock { get; set; }\n    public Func<bool>? ReplayIsManuallyPaused { get; set; }')
    # Keep sync events queued during manual OFF. Processing a phase signal must
    # not jump a frozen view. Resume applies the preset's existing phase policy.
    rep(engine, '            ApplyClockAnchors();',
        '            if (ReplayIsManuallyPaused?.Invoke() != true) ApplyClockAnchors();')
    print('Applied frozen manual-OFF overlays, pause-aware utility/item time and owned unsent input cancellation.')
