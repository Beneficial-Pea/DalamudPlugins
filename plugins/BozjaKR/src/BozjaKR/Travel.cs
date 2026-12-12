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
    bool active;
    Vector3 destination, requested, origin;
    long last;
    public bool Loading { get; private set; }
    public void Stop()
    {
        pending = null;
        Loading = false;
        last = 0;
        if (!active) return;
        nav.Stop();
        active = false;
    }

    public void Go(Vector3 from, Vector3 dest, List<Vector3> mobs, float radius, long now)
    {
        if (!nav.Ready)
        {
            Stop();
            Loading = true;
            return;
        }
        Loading = false;
        if (pending != null)
        {
            if (!pending.IsCompleted) return;
            var job = pending;
            pending = null;
            if (job.IsCanceled) { last = 0; return; }
            var route = job.GetAwaiter().GetResult();
            if (Vector3.Distance(requested, dest) > 6) { last = 0; return; }
            if (route.Count == 0) { if (active && Vector3.Distance(dest, destination) > 6) Stop(); return; }
            // Discard points already passed while the new path was being calculated.
            while (route.Count > 1 && (Vector3.Distance(from, route[0]) < 1.5f ||
                (Vector3.Distance(origin, route[0]) < 1 && Vector3.Distance(from, route[1]) < Vector3.Distance(origin, route[1]))))
                route.RemoveAt(0);
            if (active && nav.Running && SamePath(nav.Path, route)) { last = now; return; }
            nav.Move(route);
            active = true;
            destination = requested;
            last = now;
            return;
        }
        if (last > 0 && now - last < 900) return;
        bool running = active && nav.Running;
        bool unchanged = running && Vector3.Distance(dest, destination) < 5;
        if (unchanged && (radius <= 0 || mobs.Count == 0 || now - last < 2600)) return;
        var avoid = FirstRisk(from, dest, unchanged ? nav.Path : [dest], mobs, radius);
        if (unchanged && avoid == null) return;
        last = now;
        requested = dest;
        origin = from;
        pending = nav.Query(from, dest, avoid, radius);
    }

    static bool SamePath(List<Vector3> a, List<Vector3> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (Vector3.DistanceSquared(a[i], b[i]) > 0.25f) return false;
        return true;
    }

    public static Vector3? FirstRisk(Vector3 from, Vector3 dest, List<Vector3> path, List<Vector3> mobs, float radius)
    {
        if (radius <= 0) return null;
        var a = from;
        foreach (var b in path)
        {
            Vector3? first = null;
            float nearest = float.PositiveInfinity;
            foreach (var m in mobs)
            {
                float distance = Vector3.Distance(m, from);
                if (distance > 65 || Vector3.Distance(dest, m) < radius ||
                    (distance < radius && Vector3.Dot(m - from, b - from) <= 0)) continue;
                float along = Vector3.Dot(m - a, b - a);
                if (along < nearest && Rules.Clearance(a, b, m) < radius) { nearest = along; first = m; }
            }
            if (first != null) return first;
            if (Vector3.Distance(b, from) > 65) break;
            a = b;
        }
        return null;
    }
}
