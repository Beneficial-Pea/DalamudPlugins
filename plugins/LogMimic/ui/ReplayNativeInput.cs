namespace Oracle.Services;

internal sealed class ReplayNativeInput
{
    private readonly record struct InputKey(string CueId, uint ActionId, ulong TargetId);
    private readonly HashSet<InputKey> _rejected = [];

    // The caller has checked job, target, recast and casting. Auxiliary range
    // predictions are advisory; the actual game request decides acceptance.
    public bool Submit(string cueId, uint actionId, ulong targetId, Func<bool> request)
    {
        var accepted = request();
        var key = new InputKey(cueId, actionId, targetId);
        if (accepted) _rejected.Remove(key);
        else _rejected.Add(key);
        return accepted;
    }

    public bool Rejected(string cueId, uint actionId, ulong targetId) =>
        _rejected.Contains(new InputKey(cueId, actionId, targetId));
    public void Reset() => _rejected.Clear();
}
