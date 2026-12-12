using System.Numerics;
namespace BozjaKR;

interface INavigation
{
    bool Ready { get; }
    bool Running { get; }
    List<Vector3> Path { get; }
    Vector3? Snap(Vector3 point) => point;
    void Stop();
    void Move(List<Vector3> route);
    Task<List<Vector3>> Query(Vector3 from, Vector3 dest, Vector3? avoid, float radius);
}

sealed class Travel(INavigation nav)
{
    Task<List<Vector3>>? pending;
    Vector3 destination, requested, origin, checkpoint;
    Vector3? risk;
    List<Vector3>? bends, fallback;
    readonly List<Vector3> joined = [];
    int leg;
    Vector3 legEnd;
    bool opposite;
    public bool PlanningDetour => pending != null && risk.HasValue;
    bool active, recovery, detour;
    int failures, retries, interruptions;
    long since = -1, loadingSince = -1, lastCheck, sentAt, progressAt;
    public List<Vector3> Ahead() => active && nav.Running ? nav.Path : [];

    // Dismount may take several ticks. Don't keep an old movement command
    // alive through a newly occupied approach, even when Go is not being polled.
    public bool CanCoast(Vector3 from, List<Threat> mobs, float radius)
    {
        if (!active || pending != null || !nav.Running) return false;
        var path = nav.Path;
        return path.Count != 0 && (radius <= 0 || !Imminent(from, path, mobs, radius + 1, 14));
    }
    public bool Loading { get; private set; }
    public int Moves { get; private set; }
    public int Recoveries { get; private set; }

    // Only discard a pending query from this plugin. Never cancel other vnavmesh clients.
    public void Stop()
    {
        ClearPlan();
        since = loadingSince = -1;
        lastCheck = failures = retries = interruptions = 0;
        Loading = false;
        if (active) { nav.Stop(); active = false; }
    }
    bool Failed() { Stop(); return false; }
    bool Retry(long now)
    {
        ClearPlan();
        if (active && !detour) { nav.Stop(); active = false; }
        lastCheck = now + 900;
        return ++failures < 3 || Failed();
    }
    public bool Go(Vector3 from, Vector3 dest, List<Threat> mobs, float radius, long now, bool strict = false)
    {
        if (since < 0) { since = progressAt = now; checkpoint = from; }
        if (now - since > 300000) return Failed();
        if (!nav.Ready)
        {
            if (loadingSince < 0) loadingSince = now;
            Loading = true; ClearPlan();
            if (active) { nav.Stop(); active = false; }
            return now - loadingSince < 30000 || Failed();
        }
        Loading = false; loadingSince = -1;
        if (Vector3.DistanceSquared(checkpoint, from) > 2.25f)
        {
            progressAt = now; checkpoint = from; retries = interruptions = 0;
        }
        // Keep moving while there is safe ground ahead. Never run into a mob
        // while IPC is busy or an earlier route is waiting for a retry.
        if (active && radius > 0 && mobs.Count != 0 && nav.Running &&
            Imminent(from, nav.Path, mobs, radius, strict ? 11 : 6))
        {
            nav.Stop(); active = false; lastCheck = 0;
        }
        if (pending != null) return Poll(from, dest, mobs, radius, now);
        if (now < lastCheck) return true;
        bool running = active && nav.Running;
        bool same = running && Vector3.Distance(dest, destination) < 4;
        recovery = active && now - progressAt >= 6500;
        if (recovery)
        {
            if (++retries > 2) return Failed();
            Recoveries++;
            progressAt = now;
        }
        if (!running && active && now - progressAt < 6500 && ++interruptions >= 3) return Failed();
        if (same && !recovery && (radius <= 0 || mobs.Count == 0)) { lastCheck = now + 300; return true; }
        var path = same ? nav.Path : [dest];
        risk = FirstRisk(from, dest, path, mobs, radius);
        detour = same && !recovery;
        if (detour && risk == null) { lastCheck = now + 250; return true; }
        sentAt = now;
        requested = dest;
        origin = from;
        pending = nav.Query(from, dest, risk, radius);
        return true;
    }
    void ClearPlan()
    {
        pending = null; fallback = bends = null; joined.Clear(); opposite = false;
    }
    bool Poll(Vector3 from, Vector3 dest, List<Threat> mobs, float radius, long now)
    {
        var job = pending!;
        if (Vector3.Distance(requested, dest) > 6)
        {
            ClearPlan(); lastCheck = 0; return true;
        }
        if (!job.IsCompleted && now - sentAt < 5500) return true;
        pending = null;
        if (!job.IsCompletedSuccessfully)
        {
            if (job.IsFaulted) _ = job.Exception;
            return Retry(now);
        }
        if (detour && active && nav.Running && FirstRisk(from, dest, nav.Path, mobs, radius) == null)
        {
            ClearPlan(); lastCheck = now + 250; return true;
        }
        var path = new List<Vector3>(job.Result);
        var goal = bends == null ? requested : legEnd;
        bool valid = path.Count > 0 && path.All(p => float.IsFinite(p.LengthSquared())) &&
            Arrival.Horizontal(path[^1], goal) <= 1.5f;
        if (bends == null)
        {
            Trim(path, from);
            var crossing = valid ? FirstRisk(from, requested, path, mobs, radius) : null;
            if (valid && crossing == null) fallback = path;
            risk = crossing ?? FirstRisk(from, requested, [requested], mobs, radius);
            if (risk == null || (fallback != null && Length(from, fallback) <= Vector3.Distance(from, requested) + .6f))
                return Finish(from, fallback, mobs, radius, now);
            return Plan(from, mobs, radius, now);
        }
        // Intermediate turns are terrain-checked independently. Link from the
        // actual end of each answer, never from an assumed waypoint on the map.
        var start = joined.Count == 0 ? origin : joined[^1];
        if (!valid || FirstRisk(start, goal, path, mobs, radius) != null)
            return OtherSide(from, mobs, radius, now);
        foreach (var point in path)
            if (joined.Count == 0 || Vector3.DistanceSquared(point, joined[^1]) > .0025f) joined.Add(point);
        if (++leg < bends.Count) return NextLeg(from, mobs, radius, now);
        var route = new List<Vector3>(joined);
        Trim(route, from);
        if (FirstRisk(from, requested, route, mobs, radius) != null)
            return OtherSide(from, mobs, radius, now);
        if (fallback != null && Length(from, fallback) <= Length(from, route) + .4f &&
            FirstRisk(from, requested, fallback, mobs, radius) == null) route = fallback;
        return Finish(from, route, mobs, radius, now);
    }
    void Trim(List<Vector3> path, Vector3 from)
    {
        while (path.Count > 1 && (Vector3.Distance(from, path[0]) < .35f ||
            (Vector3.Distance(origin, path[0]) < .35f && Vector3.Distance(from, path[1]) < Vector3.Distance(origin, path[1]))))
            path.RemoveAt(0);
    }
    bool Plan(Vector3 from, List<Threat> mobs, float radius, long now, Vector3? rejected = null)
    {
        leg = 0; joined.Clear(); origin = from;
        bends = Detours.Find(from, requested, risk!.Value, mobs, radius, rejected);
        if (bends == null || (fallback != null && Length(from, bends) + .6f >= Length(from, fallback)))
            return Finish(from, fallback, mobs, radius, now);
        return NextLeg(from, mobs, radius, now);
    }
    bool NextLeg(Vector3 from, List<Threat> mobs, float radius, long now)
    {
        var start = joined.Count == 0 ? origin : joined[^1];
        var point = leg == bends!.Count - 1 ? requested : nav.Snap(bends[leg]);
        if (point is not Vector3 next || !float.IsFinite(next.LengthSquared()) || Detours.Unsafe(next, mobs, radius))
            return OtherSide(from, mobs, radius, now);
        legEnd = next;
        sentAt = now;
        pending = nav.Query(start, next, null, 0);
        return true;
    }
    bool OtherSide(Vector3 from, List<Threat> mobs, float radius, long now)
    {
        if (opposite) return Finish(from, fallback, mobs, radius, now);
        opposite = true;
        return Plan(from, mobs, radius, now, bends![0]);
    }
    bool Finish(Vector3 from, List<Vector3>? route, List<Threat> mobs, float radius, long now)
    {
        ClearPlan();
        if (route == null || route.Count == 0 || FirstRisk(from, requested, route, mobs, radius) != null)
            return Retry(now);
        if (detour && active && nav.Running)
        {
            var current = nav.Path;
            lastCheck = now + 250;
            if (SamePath(current, route) ||
                (current.Count > 0 && Vector3.Dot(current[0] - from, route[0] - from) < 0)) return true;
        }
        nav.Move(route);
        Moves++;
        if (!active || recovery) { checkpoint = from; progressAt = now; }
        active = true;
        destination = requested;
        failures = 0;
        lastCheck = now + 250;
        return true;
    }
    static bool Imminent(Vector3 from, List<Vector3> path, List<Threat> mobs, float radius, float remaining)
    {
        foreach (var point in path)
        {
            float length = Vector3.Distance(from, point);
            if (length < .01f) continue;
            var end = length > remaining ? Vector3.Lerp(from, point, remaining / length) : point;
            foreach (var mob in mobs) if (Detours.Blocked(from, end, mob, radius)) return true;
            if (length >= remaining) break;
            remaining -= length;
            from = point;
        }
        return false;
    }
    static float Length(Vector3 from, List<Vector3> route)
    {
        float d = 0;
        foreach (var to in route) { d += Vector3.Distance(from, to); from = to; }
        return d;
    }
    static bool SamePath(List<Vector3> a, List<Vector3> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (Vector3.DistanceSquared(a[i], b[i]) > 0.25f) return false;
        return true;
    }
    public static Vector3? FirstRisk(Vector3 from, Vector3 dest, List<Vector3> path, List<Threat> mobs, float radius)
    {
        if (radius <= 0) return null;
        var a = from;
        foreach (var b in path)
        {
            Vector3? first = null;
            float nearest = float.PositiveInfinity;
            foreach (var mob in mobs)
            {
                var m = mob.Position;
                float along = Vector3.Dot(m - a, b - a);
                if (along < nearest && Detours.Blocked(a, b, mob, radius)) { nearest = along; first = m; }
            }
            if (first != null) return first;
            a = b;
        }
        return null;
    }
}
