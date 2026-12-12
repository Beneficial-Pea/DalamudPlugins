using System.Numerics;
namespace BozjaKR;

interface INavigation
{
    bool Ready { get; }
    bool Running { get; }
    List<Vector3> Path { get; }
    void Stop();
    void Move(List<Vector3> route);
    Task<List<Vector3>> Query(Vector3 from, Vector3 dest, Vector3? avoid, float radius);
}

sealed class Travel(INavigation nav)
{
    Task<List<Vector3>>? pending;
    Vector3 destination, requested, origin, checkpoint;
    Vector3? risk;
    bool active, recovery, detour;
    int failures, retries, interruptions;
    long since = -1, loadingSince = -1, lastCheck, sentAt, progressAt;
    public Vector3 Ahead(Vector3 position)
    {
        if (!active || !nav.Running) return position;
        var path = nav.Path;
        return path.Count == 0 ? position : path[0];
    }
    public bool Loading { get; private set; }
    public int Moves { get; private set; }
    public int Recoveries { get; private set; }

    // Only discard a pending query from this plugin. Never cancel other vnavmesh clients.
    public void Stop()
    {
        pending = null;
        since = loadingSince = -1;
        lastCheck = failures = retries = interruptions = 0;
        Loading = false;
        if (active) { nav.Stop(); active = false; }
    }
    bool Failed() { Stop(); return false; }
    bool Retry(long now)
    {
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
            Loading = true; pending = null;
            if (active) { nav.Stop(); active = false; }
            return now - loadingSince < 30000 || Failed();
        }
        Loading = false; loadingSince = -1;
        if (Vector3.DistanceSquared(checkpoint, from) > 2.25f)
        {
            progressAt = now; checkpoint = from; retries = interruptions = 0;
        }
        if (pending != null)
        {
            var job = pending;
            if (!job.IsCompleted && Vector3.Distance(dest, requested) > 9)
            {
                pending = null;
                lastCheck = 0;
                return true;
            }
            if (!job.IsCompleted && now - sentAt < 5500) return true;
            pending = null;
            if (!job.IsCompleted || job.IsCanceled || job.IsFaulted)
            {
                if (job.IsFaulted) _ = job.Exception;
                return Retry(now);
            }
            if (Vector3.Distance(requested, dest) > 6) { lastCheck = 0; return true; }
            var route = new List<Vector3>(job.GetAwaiter().GetResult());
            if (route.Count == 0 || route.Any(p => !float.IsFinite(p.LengthSquared()))) return Retry(now);
            while (route.Count > 1 && (Vector3.Distance(from, route[0]) < 1.5f ||
                (Vector3.Distance(origin, route[0]) < 1 && Vector3.Distance(from, route[1]) < Vector3.Distance(origin, route[1]))))
                route.RemoveAt(0);
            // In a skirmish a detour around one mob can still cross a second one.
            if (strict && FirstRisk(from, dest, route, mobs, radius) != null)
            {
                if (active) { nav.Stop(); active = false; }
                return Retry(now);
            }
            // A delayed reply must never turn the player back towards the old starting point.
            if (detour && active && nav.Running)
            {
                var current = nav.Path;
                lastCheck = now + 1800;
                if (SamePath(current, route) || risk is not Vector3 center ||
                    FirstRisk(from, dest, current, mobs, radius) is not Vector3 remaining ||
                    Vector3.DistanceSquared(center, remaining) > 9 ||
                    Clearance(from, route, center) <= Clearance(from, current, center) + 0.8f ||
                    Length(from, route) > Length(from, current) + Math.Max(24, 3 * radius) ||
                    (current.Count > 0 && Vector3.Dot(current[0] - from, route[0] - from) < 0)) return true;
            }
            nav.Move(route);
            Moves++;
            if (!active || recovery) { checkpoint = from; progressAt = now; }
            active = true;
            destination = requested;
            failures = 0;
            lastCheck = now + 700;
            return true;
        }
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
        if (strict && risk != null && active) { nav.Stop(); active = false; detour = false; }
        if (detour && risk == null) { lastCheck = now + 250; return true; }
        sentAt = now;
        requested = dest;
        origin = from;
        // Keep the destination reachable if its final few metres overlap a detection circle.
        var clearance = risk is Vector3 m ? Math.Min(radius, Math.Max(0, Vector3.Distance(dest, m) - 1)) : radius;
        pending = nav.Query(from, dest, clearance > 0 ? risk : null, clearance);
        return true;
    }
    static float Length(Vector3 from, List<Vector3> route)
    {
        float d = 0;
        foreach (var to in route) { d += Vector3.Distance(from, to); from = to; }
        return d;
    }
    static float Clearance(Vector3 from, List<Vector3> route, Vector3 center)
    {
        float d = float.PositiveInfinity;
        foreach (var to in route) { d = Math.Min(d, Rules.Clearance(from, to, center)); from = to; }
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
                float distance = Vector3.Distance(m, from);
                if (distance > 65 || (distance < radius && Vector3.Dot(m - from, b - from) <= 0)) continue;
                float along = Vector3.Dot(m - a, b - a);
                if (along < nearest && mob.Intersects(a, b, radius)) { nearest = along; first = m; }
            }
            if (first != null) return first;
            if (Vector3.Distance(b, from) > 65) break;
            a = b;
        }
        return null;
    }
}
