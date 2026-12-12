using BozjaKR;
using System.Numerics;
int checks = 0;
void Check(bool good, string label)
{
    if (!good) throw new Exception(label);
    Console.WriteLine($"PASS {++checks} {label}");
}
List<Mode> sent = [];
var r = new Rotation(sent.Add);
for (int i = 0; i < 600; i++)
{
    ushort mob = (ushort)(i % 3 == 0 ? 0 : 123);
    bool inside = i % 40 < 34;
    _ = Rules.Target(123, inside ? (ushort)123 : (ushort)0, mob);
    r.Field(inside, i * 100);
}
Check(sent.SequenceEqual([Mode.Henched]), "60s, 600 updates, 15 ID gaps, no repeated commands");
r.Field(false, 62000);
Check(sent.Count == 1, "brief dropout");
r.Field(false, 64000);
r.Field(false, 65000);
Check(sent.SequenceEqual([Mode.Henched, Mode.Off]), "confirmed exit");
r.Field(true, 66000);
for (int i = 0; i < 500; i++) r.Set(Mode.Auto);
Check(sent.SequenceEqual([Mode.Henched, Mode.Off, Mode.Henched, Mode.Auto]), "direct CE switch");
Check(Rules.Target(42, 42, 42) && !Rules.Target(42, 42, 0) && !Rules.Target(42, 43, 42) && !Rules.Target(42, 42, 41) && !Rules.Target(0, 0, 0), "strict FATE IDs");
Check(!Rules.Enter(11) && Rules.Enter(10) && Rules.Enter(1) && !Rules.Enter(0), "CE timing");
Check(Enumerable.Range(1, 32).Where(i => Rules.Regular(920, i) || Rules.Regular(975, i)).SequenceEqual(Enumerable.Range(1, 32).Except([4, 8, 12, 16, 19, 23, 31, 32])), "exclude raids and duels");
Check(!Rules.Regular(920, 17) && !Rules.Regular(975, 1) && !Rules.Regular(0, 1), "territory isolation");
Check(Rules.Clearance(Vector3.Zero, new(10, 0, 0), new(5, 0, 3)) == 3, "route clearance");
foreach (uint map in new uint[] { 920, 975 })
    Check(Rules.Pads(map).Where(p => p.Area > 0).All(p => Rules.Area(map, new(p.X, 0, p.Z)) == p.Area), $"pad mapping {map}");
var ce = new Requests();
var ask = ce.Decide(920, 1, 2, true, false, 45, 5000);
Check(ask == Request.Register, "immediate registration");
ce.Sent(2, ask, 5000);
Check(ce.Decide(920, 1, 2, true, false, 44, 6000) == Request.None, "no duplicate registration");
Check(ce.Decide(920, 1, 2, false, true, 11, 6500) == Request.None, "wait until last ten seconds");
Check(ce.Decide(920, 1, 2, false, true, 10, 6600) == Request.Enter, "switch to entry despite registration cooldown");
Check(ce.Decide(920, 2, 2, true, false, 10, 9000) == Request.None, "ambiguous list");
Check(ce.Decide(920, 1, 16, true, false, 10, 9000) == Request.None, "raid blocked");
Check(Requests.Matches("시험 교전에 참가 신청하시겠습니까?", "시험 교전", Request.Register)
    && !Requests.Matches("시험 교전 참가 신청을 취소하시겠습니까?", "시험 교전", Request.Register)
    && !Requests.Matches("다른 교전에 입장하시겠습니까?", "시험 교전", Request.Enter)
    && !Requests.Matches("시험 교전에 참가 신청하시겠습니까?", "시험 교전", Request.None), "dialog checks");
var nav = new FakeNav();
var mover = new Travel(nav);
Vector3 start = Vector3.Zero, end = new(100, 0, 0), near = new(23, 0, 0), far = new(49, 0, 0);
void At(long t, params Vector3[] mobs) => mover.Go(start, end, [.. mobs], 12, t);
At(100);
Check(mover.Loading && nav.Queries == 0, "navmesh load wait");
nav.Ready = true;
At(200, far, near);
Check(nav.Queries == 1 && nav.Avoid == near, "nearest risk on the segment");
nav.Pending.SetResult([start, new(23, 0, 16), end]);
At(300);
Check(nav.Running && nav.Path.Count == 2, "one continuous route");
for (int i = 4; i < 101; i++) At(i * 100);
Check(nav.Moves == 1 && nav.Stops == 0 && nav.Queries == 1, "no restart during stable travel");
At(10200, new Vector3(14, 0, 10));
At(10400);
Check(nav.Running && nav.Queries == 2 && nav.Stops == 0, "keep moving while recalculating");
nav.Pending.SetResult([start, new(23, 0, 16), end]);
At(10600);
Check(nav.Moves == 1, "do not send identical route");
At(14500, new Vector3(14, 0, 10));
nav.Pending.SetResult([start, new(18, 0, -15), end]);
At(14600);
Check(nav.Moves == 2 && nav.Stops == 0, "replace route without stopping");
At(18000, new Vector3(17, 0, -16));
mover.Stop();
nav.Pending.SetResult([start, end]);
At(18200);
Check(nav.Stops == 1 && nav.Moves == 2, "ignore canceled movement");
Check(Travel.FirstRisk(start, end, [end], [new(-2, 0, 0)], 10) == null, "do not turn back when leaving detection range");
Check(Travel.FirstRisk(start, end, [end], [new(10, 0, 15)], 10) == null, "outside radius");

foreach (uint map in new uint[] { 920, 975 })
{
    var pads = Rules.Pads(map);
    var selected = pads[^1];
    Vector3 position = new(selected.X, 0, selected.Z);
    Vector3 other = new(pads[1].X, 0, pads[1].Z);
    Vector3 camp = new(pads[0].X, 0, pads[0].Z);
    Check(!Rules.MustReturn(map, selected.Area, position) && Rules.MustReturn(map, selected.Area, other), $"foreign CE return decision {map}");
    Check(Rules.AtBase(map, camp) && !Rules.AtBase(map, other) && !Rules.Arrived(selected, camp) && Rules.Arrived(selected, position), $"base and destination recognition {map}");
}

class FakeNav : INavigation
{
    public bool Ready { get; set; }
    public bool Running { get; private set; }
    public List<Vector3> Path { get; private set; } = [];
    public int Queries, Moves, Stops;
    public Vector3? Avoid;
    public TaskCompletionSource<List<Vector3>> Pending = new();
    public void Move(List<Vector3> route) { Running = true; Path = route; Moves++; }
    public void Stop() { Running = false; Stops++; }
    public Task<List<Vector3>> Query(Vector3 from, Vector3 dest, Vector3? avoid, float radius)
    { Queries++; Avoid = avoid; Pending = new(); return Pending.Task; }
}
