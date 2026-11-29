"""Treat auxiliary range predictions as advice; use real game input outcomes."""
import json
import shutil


def apply(root, assets):
    for name in ['ReplayNativeInput.cs', 'LogMimicService.NativeInput.cs']:
        shutil.copyfile(assets / name, root / 'Oracle/Services' / name)

    def rep(path, old, new):
        p = root / path
        source = p.read_text(encoding='utf-8')
        if source.count(old) != 1:
            raise RuntimeError(f'Native range anchor {path}: {old[:100]} ({source.count(old)})')
        p.write_text(source.replace(old, new), encoding='utf-8')

    svc = 'Oracle/Services/LogMimicService.cs'
    rep(svc, '        _stallHistory.ResetActive();\n        _lastNativeAccepted = null;',
        '        _stallHistory.ResetActive();\n        _nativeInput.Reset();\n        _lastNativeAccepted = null;')
    rep(svc, '''        var returned = manager->UseAction(ActionType.Action, actionId, targetId);
        var sent = ReplayNativeRequest.Accepted(returned, beforeWindow, ReplayNativeTiming.Read(manager), actionId, targetId);''',
        '''        var sent = _nativeInput.Submit(cue.Id, actionId, targetId, () =>
        {
            var returned = manager->UseAction(ActionType.Action, actionId, targetId);
            return ReplayNativeRequest.Accepted(returned, beforeWindow, ReplayNativeTiming.Read(manager), actionId, targetId);
        });''')
    rep(svc, '        _state = sent ? I18n.Format("replay.sent", ActionLookup.GetName(cue.ActionId)) : I18n.Format("replay.retry", ActionLookup.GetName(cue.ActionId));',
        '''        _adaptiveTargetBlocked = !sent && queueGcd;
        _state = sent ? I18n.Format("replay.sent", ActionLookup.GetName(cue.ActionId))
            : I18n.Format("native_input.rejected", ActionLookup.GetName(actionId));
        if (!sent && target != null && AttackTargetBlockReason(actionId, target, includeRangeAdvice: true) is { } advice)
            _state += "\\n" + I18n.Format("native_input.advice", advice);''')
    rep('Oracle/Services/LogMimicService.ClockHold.cs',
        'AttackTargetBlockReason(id,target) != null\n                    || manager->GetActionStatus',
        'AttackTargetBlockReason(id,target) != null || _nativeInput.Rejected(cue.Id,id,target.GameObjectId)\n                    || manager->GetActionStatus')
    texts = {
        'native_input.rejected': ('The game did not accept {0}. Waiting and retrying the same record.', '게임이 {0} 입력을 받지 않아 같은 기록부터 재시도 중입니다.'),
        'native_input.advice': ('Additional check (advisory): {0}', '추가 검사 참고: {0}'),
    }
    for lang, index in [('en', 0), ('ko', 1)]:
        p = root / f'Oracle/Data/I18n/{lang}.json'
        messages = json.loads(p.read_text(encoding='utf-8'))
        messages.update({key: value[index] for key, value in texts.items()})
        p.write_text(json.dumps(messages, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    print('Applied advisory-only range checks and actual native input acceptance for replay.')
