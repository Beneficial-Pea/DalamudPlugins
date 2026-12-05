namespace Oracle.Services;

// Manual OFF pauses replay time, not the game's cooldowns or the encounter.
// Ordinary untargetable downtime never enters this state, so its preparations
// can still use encounter time while the damage queue waits for a target.
internal sealed class ReplayManualPause<T> where T : class
{
    private double _offset;
    private float _heldElapsed;
    private Dictionary<string, T?>? _upcoming;
    public bool IsPaused { get; private set; }
    public IReadOnlyDictionary<string, T?>? Upcoming => _upcoming;
    public float Elapsed(float encounterElapsed) => IsPaused ? _heldElapsed : (float)(encounterElapsed - _offset);

    public void Pause(float encounterElapsed, IReadOnlyDictionary<string, T?>? upcoming)
    {
        if (IsPaused || !float.IsFinite(encounterElapsed)) return;
        _heldElapsed = Elapsed(encounterElapsed);
        IsPaused = true;
        CaptureUpcoming(upcoming);
    }

    public void CaptureUpcoming(IReadOnlyDictionary<string, T?>? upcoming)
    {
        if (IsPaused && _upcoming == null && upcoming != null) _upcoming = new(upcoming);
    }

    public void Resume(float encounterElapsed)
    {
        if (!IsPaused || !float.IsFinite(encounterElapsed)) return;
        _offset = (double)encounterElapsed - _heldElapsed;
        IsPaused = false;
        _upcoming = null;
    }

    public void Complete(string cueId)
    {
        // A real acknowledgement from an already-sent action may arrive after
        // OFF. Remove only that row; never recalculate the other frozen rows.
        if (_upcoming?.ContainsKey(cueId) == true) _upcoming[cueId] = null;
    }

    public void Reset() { _offset = 0; _heldElapsed = 0; IsPaused = false; _upcoming = null; }
}
