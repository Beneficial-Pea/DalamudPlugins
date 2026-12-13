using System.Numerics;

namespace BozjaKR;

// Positions are estimates. The server does not expose each monster's reset radius.
internal readonly record struct PullLimit(Vector3 Origin, Vector3 Leader, float Radius)
{
    public bool Allows(Vector3 point) =>
        Arrival.Horizontal(Origin, point) <= Radius && Arrival.Horizontal(Leader, point) <= Radius &&
        Math.Abs(Origin.Y - point.Y) <= 7;
}

internal readonly record struct Quarry(ulong Id, Vector3 Position, bool Mine, bool Busy);

internal sealed class FarmPull
{
    ulong first, seeking, focus;
    Vector3 origin, seen;
    long began, seekAt, settledAt;
    bool settled;
    public int Count { get; private set; }
    public bool Gathering => first != 0 && !settled && seeking != 0;
    public bool Settled => settled;
    public PullLimit? Limit { get; private set; }
    public readonly HashSet<ulong> Planned = [];
    public string Reason { get; private set; } = "";

    public void Reset()
    {
        first = seeking = focus = 0;
        Count = 0; settled = false; Limit = null; Reason = "";
        Planned.Clear();
    }
    public void Finish(long now, string reason)
    {
        if (first == 0 || settled) return;
        settled = true; settledAt = now; Reason = reason;
        seeking = 0; Limit = null; Planned.Clear();
    }
    public bool WaitForGroup(long now) => settled && Count > 1 && now - settledAt < 1800;
    public static uint Ranged(uint job) => job switch
    {
        1 or 19 => 24, 3 or 21 => 46, 32 => 3624, 37 => 16143, _ => 0
    };
    public static bool FreeTarget(ulong id) => id is 0 or 0xE0000000;

    public ulong Select(List<Quarry> nearby, Vector3 pos, bool combat, bool danger,
        int wanted, int radius, int seconds, long now)
    {
        wanted = Math.Clamp(wanted, 1, 8);
        radius = Math.Clamp(radius, 8, 30);
        seconds = Math.Clamp(seconds, 5, 20);
        Planned.Clear();
        var ours = nearby.Where(m => m.Mine).ToList();
        Count = ours.Count;
        float Distance(Quarry m) => Arrival.Horizontal(pos, m.Position);
        if (Count == 0)
        {
            // Never continue down the list while an existing pull has lost aggro.
            if (combat)
            {
                Finish(now, "대상 확인");
                return 0;
            }
            if (first != 0) Reset();
            var free = nearby.Where(m => !m.Busy).OrderBy(m => m.Id == seeking ? 0 : 1)
                .ThenBy(Distance).ToList();
            if (free.Count == 0) { seeking = 0; return 0; }
            var opener = free[0];
            // Prefer a cluster over an isolated opener only when it is close by.
            if (!danger && wanted > 1 && opener.Id != seeking)
            {
                float reach = Distance(opener) + 10;
                opener = free.Where(m => Distance(m) <= reach)
                    .OrderByDescending(m => Math.Min(wanted, free.Count(n =>
                        Arrival.Horizontal(n.Position,m.Position) <= radius && Math.Abs(n.Position.Y-m.Position.Y) <= 7)))
                    .First();
            }
            seeking = opener.Id; seen = opener.Position;
            if (!danger)
                foreach (var m in free.Where(m => m.Id != seeking && Arrival.Horizontal(m.Position, seen) <= radius &&
                    Math.Abs(m.Position.Y - seen.Y) <= 7).Take(wanted - 1)) Planned.Add(m.Id);
            return seeking;
        }
        if (first == 0)
        {
            var lead = ours.FirstOrDefault(m => m.Id == seeking);
            if (lead.Id == 0) lead = ours.MinBy(Distance);
            first = lead.Id;
            origin = first == seeking ? seen : lead.Position;
            began = now; seeking = 0;
        }
        if (!settled)
        {
            var leader = ours.FirstOrDefault(m => m.Id == first);
            var limit = new PullLimit(origin, leader.Position, radius);
            Limit = limit;
            if (Count >= wanted) Finish(now, "목표 달성");
            else if (danger) Finish(now, "추가 몰이 중지");
            else if (leader.Id == 0 || !limit.Allows(pos) || !limit.Allows(leader.Position))
                Finish(now, "첫 몹 거리 제한");
            else if (now - began >= seconds * 1000L) Finish(now, "시간 제한");
            else
            {
                var options = nearby.Where(m => !m.Mine && !m.Busy && limit.Allows(m.Position))
                    .OrderBy(m => m.Id == seeking ? 0 : 1)
                    .ThenBy(m => Distance(m) + .5f * Arrival.Horizontal(m.Position, origin))
                    .Take(wanted - Count).ToList();
                var next = options.FirstOrDefault();
                if (next.Id == 0) Finish(now, "주변 대상 없음");
                else if (next.Id == seeking && now - seekAt >= 4500) Finish(now, "추가 접근 종료");
                else
                {
                    if (seeking != next.Id) { seeking = next.Id; seekAt = now; }
                    foreach (var m in options) Planned.Add(m.Id);
                    return seeking;
                }
            }
        }
        // One-way transition: kills do not open slots for another pull.
        var target = ours.FirstOrDefault(m => m.Id == focus && Distance(m) <= 6);
        if (target.Id == 0)
            target = ours.OrderBy(m => Distance(m) > 6)
                .ThenByDescending(m => ours.Count(n => Arrival.Horizontal(n.Position, m.Position) <= 5))
                .ThenBy(Distance).First();
        return focus = target.Id;
    }
}
