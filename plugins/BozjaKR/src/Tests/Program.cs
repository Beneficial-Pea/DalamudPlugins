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
Check(sent.Count == 1, "4-second dropout preserves Henched");
r.Field(false, 67000);
Check(sent.SequenceEqual([Mode.Henched, Mode.Off]), "confirmed exit");
r.Field(true, 68000);
for (int i = 0; i < 500; i++) r.Set(Mode.Auto);
Check(sent.SequenceEqual([Mode.Henched, Mode.Off, Mode.Henched, Mode.Auto]), "direct CE switch");
Check(Rules.Target(42, 42, 42) && !Rules.Target(42, 42, 0) && !Rules.Target(42, 43, 42) && !Rules.Target(42, 42, 41) && !Rules.Target(0, 0, 0), "strict FATE IDs");
Check(!Rules.Enter(11) && Rules.Enter(10) && Rules.Enter(1) && !Rules.Enter(0), "CE timing");
Check(Enumerable.Range(1, 32).Where(i => Rules.Regular(920, i) || Rules.Regular(975, i)).SequenceEqual(Enumerable.Range(1, 32).Except([4, 8, 12, 16, 19, 23, 31, 32])), "exclude raids and duels");
Check(!Rules.Regular(920, 17) && !Rules.Regular(975, 1) && !Rules.Regular(0, 1), "territory isolation");
Check(Rules.Clearance(Vector3.Zero, new(10, 0, 0), new(5, 0, 3)) == 3, "route clearance");

var ce = new Requests();
var ask = ce.Decide(920, 1, 2, true, false, 45, 5000);
Check(ask == Request.Register, "immediate registration");
ce.Sent(2, ask, 5000);
Check(ce.Decide(920, 1, 2, true, false, 44, 6000) == Request.None, "no duplicate registration");
Check(ce.Decide(920, 1, 2, false, true, 11, 6500) == Request.None, "wait until last ten seconds");
Check(ce.Decide(920, 1, 2, false, true, 10, 6600) == Request.Enter, "switch to entry despite registration cooldown");
Check(ce.Decide(920, 2, 2, true, false, 10, 9000) == Request.Register, "multiple offers require row match");
Check(ce.Decide(920, 1, 16, true, false, 10, 9000) == Request.None, "raid blocked");
Check(Requests.Matches("시험 교전에 참가 신청하시겠습니까?", "시험 교전", Request.Register)
    && !Requests.Matches("시험 교전 참가 신청을 취소하시겠습니까?", "시험 교전", Request.Register)
    && !Requests.Matches("다른 교전에 입장하시겠습니까?", "시험 교전", Request.Enter)
    && !Requests.Matches("시험 교전에 참가 신청하시겠습니까?", "시험 교전", Request.None), "dialog checks");
var nav = new FakeNav();
var mover = new Travel(nav);
Vector3 start = Vector3.Zero, end = new(100, 0, 0), near = new(23, 0, 0), far = new(49, 0, 0);
void At(long t, params Vector3[] mobs) => mover.Go(start, end, mobs.Select(v => new Threat(v)).ToList(), 12, t);
At(100);
Check(mover.Loading && nav.Queries == 0, "navmesh load wait");
nav.Ready = true;
At(200, far, near);
Check(nav.Queries == 1 && nav.Avoid == near, "nearest risk on the segment");
nav.Pending.SetResult([start, new(23, 0, 16), end]);
At(300);
Check(nav.Running && nav.Path.Count == 2, "one continuous route");
for (int i = 4; i < 101; i++) { start = new(i * 0.04f, 0, i * 0.025f); At(i * 100); }
Check(nav.Moves == 1 && nav.Stops == 0 && nav.Queries == 1, "no restart during stable travel");
At(10200, new Vector3(14, 0, 10));
At(10400, new Vector3(14, 0, 10));
Check(nav.Running && nav.Queries == 2 && nav.Stops == 0, "keep moving while recalculating");
nav.Pending.SetResult([start, new(23, 0, 16), end]);
At(10600, new Vector3(14, 0, 10));
Check(nav.Moves == 1, "do not send identical route");
start = new(6, 0, 4); At(14500, new Vector3(14, 0, 10));
nav.Pending.SetResult([start, new(22, 0, -11), end]);
At(14600, new Vector3(14, 0, 10));
Check(nav.Moves == 2 && nav.Stops == 0, "replace route without stopping");
At(18000, new Vector3(19, 0, -9));
mover.Stop();
nav.Pending.SetResult([start, end]);
At(18200);
Check(nav.Stops == 1 && nav.Moves == 2, "ignore canceled movement");
Check(Travel.FirstRisk(start, end, [end], [new(new(-2, 0, 0))], 10) == null, "do not turn back when leaving detection range");
Check(Travel.FirstRisk(start, end, [end], [new(new(10, 0, 15))], 10) == null, "outside radius");

foreach (uint map in new uint[] { 920, 975 })
{
    var pads = Rules.Pads(map);
    var selected = pads[^1];
    Vector3 position = new(selected.X, 0, selected.Z);
    Vector3 other = new(pads[1].X, 0, pads[1].Z);
    Vector3 camp = new(pads[0].X, 0, pads[0].Z);
    Check(Sector.Ce(map, map == 920 ? 15 : 28) == selected.Area && Sector.Ce(map, map == 920 ? 6 : 22) != selected.Area, $"foreign CE by ID {map}");
    Check(Rules.AtBase(map, camp) && !Rules.AtBase(map, other) && !Rules.Arrived(selected, camp) && Rules.Arrived(selected, position), $"base and destination recognition {map}");
}

var cases = new (uint Map, int Sector, int[] Fates, int[] Ces)[]{
    (920,1,Enumerable.Range(1597,10).ToArray(),[1,2,3,5]),
    (920,2,Enumerable.Range(1607,10).ToArray(),[6,7,9,10]),
    (920,3,Enumerable.Range(1617,12).ToArray(),[11,13,14,15]),
    (975,1,Enumerable.Range(1717,8).ToArray(),[17,20,21,29]),
    (975,2,Enumerable.Range(1725,8).ToArray(),[22,24,25,26]),
    (975,3,Enumerable.Range(1733,10).ToArray(),[18,27,28,30])};
foreach (var c in cases)
    Check(c.Fates.All(f => Sector.Fate(c.Map, f) == c.Sector) && c.Ces.All(i => Sector.Ce(c.Map, i) == c.Sector), $"{c.Map} sector {c.Sector} event catalog");
Check(Sector.Fate(920, 1717) == 0 && Sector.Fate(975, 1597) == 0 && Sector.Ce(975, 31) == 0, "unknown and duel excluded");
var config = new Selection();
Candidate[] choices = [new(1, 20, 94, 180), new(2, 30, 1, 12), new(3, 50, 60, 200), new(4, 65, 5, 200)];
Check(config.Pick(choices, 0, 85, 60, 0) == 4, "avoid almost finished and expiring FATEs");
Check(config.Pick(choices, 1, 85, 60, 0) == 1, "finish active FATE");
config.Defer(4, 1000);
Check(config.Pick(choices, 0, 85, 60, 60999) == 3 && config.Pick(choices, 0, 85, 60, 61000) == 4, "60 second exclusion");
var modes = new List<Mode>();
var rot = new Rotation(modes.Add);
rot.Track(true, true, false, 0);
for (int i = 1; i <= 80; i++) rot.Track(false, true, false, i * 100);
rot.Track(true, true, false, 8100);
Check(modes.SequenceEqual([Mode.Henched]), "8s without local ID, event still listed");
rot.Track(false, true, true, 8200);
Check(modes.SequenceEqual([Mode.Henched, Mode.Off]), "confirmed completion ends rotation immediately");
var chase = new Chase();
Check(chase.Follow(1, 3.1f) && chase.Follow(1, 2.2f) && !chase.Follow(1, 1.9f) && !chase.Follow(1, 2.8f), "no melee threshold oscillation");
var testNav = new FakeNav { Ready = true };
var drive = new Travel(testNav);
Vector3 zero = default;
var longEnd = new Vector3(1500, 0, 0);
for (int i = 0; i <= 1200; i++)
{
    var pos = new Vector3(i, 0, 0);
    drive.Go(pos, longEnd, [new(new Vector3(i + 30, 0, 10), Sense.Sight, 0)], 16, i * 100);
    if (testNav.Queries > 0) testNav.Pending.TrySetResult([pos, longEnd]);
}
Check(testNav.Moves == 1 && testNav.Stops == 0 && testNav.Queries == 1, "120s uninterrupted travel behind sight mobs, one move");
bool ok = true;
for (int i = 1201; i <= 1500 && ok; i++)
{
    ok = drive.Go(new(1200, 0, 0), longEnd, [], 0, i * 100);
    testNav.Pending.TrySetResult([longEnd]);
}
Check(!ok && drive.Recoveries == 2 && !testNav.Running, "stationary recovery twice then abandon");
var hung = new FakeNav { Ready = true };
var pending = new Travel(hung);
pending.Go(zero, end, [], 0, 0);
hung.Pending.SetResult([end]);
pending.Go(zero, end, [], 0, 100);
ok = true;
for (int i = 1; i <= 30 && ok; i++) ok = pending.Go(zero, new(0, 0, 90), [], 0, i * 1000);
Check(!ok && !hung.Running && hung.Queries == 4, "unresponsive replacement stops old path with limited retries");
var noMesh = new Travel(new FakeNav());
Check(noMesh.Go(zero, end, [], 0, 0) && !noMesh.Go(zero, end, [], 0, 30000), "mesh timeout");
var danger = new Vector3(30, 0, 10);
Check(!new Threat(danger, Sense.Sight, 0).Intersects(zero, end, 16) &&
    new Threat(danger, Sense.Sight, MathF.PI).Intersects(zero, end, 16), "front vs rear");
Check(new Threat(danger, Sense.Sound).Intersects(zero, end, 16) &&
    !new Threat(danger, Sense.Magic).Intersects(zero, end, 16), "sound and magic travel");
Check(Travel.FirstRisk(zero, new(50, 0, 0), [new(50, 0, 0)], [new(new(40, 0, 0))], 16) != null, "notice risk close to destination");
Offer option = new(6, "시험 교전", false, true, 10);
List<Offer> offers = [new(16, "공략전", true, false, 50), new(5, "두 번째", true, false, 20), option];
Check(RecruitmentPlan.Choose(920, offers, 5) == option, "10s CE entry takes priority over signup");
List<Widget> labels = [new("시험 교전", 3, 44), new("두 번째", 4, 55)];
List<Widget> buttons = [new("입장", 1, 55), new("입장", 2, 44)];
Check(RecruitmentPlan.Pick(Request.Enter, option, offers, labels, buttons) == 2, "match multi-row button by group not array order");
Check(RecruitmentPlan.Pick(Request.Enter, option, offers, [], buttons) == 0 &&
    RecruitmentPlan.Pick(Request.Enter, option, offers, [new("시험 교전", 3, 44), new("두 번째", 4, 44)], buttons) == 0, "no ambiguous CE clicks");
Check(!Requests.Matches("시험 교전에 참가 신청하시겠습니까?", "시험 교전", Request.Enter), "reject signup prompt while entering");
var budget = new ReturnBudget();
for (int i = 0; i < 4; i++) budget.Sent();
Check(!budget.Allow(1000), "four transfer limit");
budget.Reset();
Check(budget.Allow(1) && !budget.Allow(90001), "return timeout");

var reverseNav = new FakeNav { Ready = true };
var reverse = new Travel(reverseNav);
reverse.Go(zero, end, [], 16, 0);
reverseNav.Pending.SetResult([zero, end]);
reverse.Go(zero, end, [], 16, 100);
List<Threat> risk = [new(new(45, 0, 0))];
reverse.Go(new(10, 0, 0), end, risk, 16, 1500);
reverseNav.Pending.SetResult([new(10, 0, 0), new(11, 0, 18), end]);
reverse.Go(new(16, 0, 0), end, risk, 16, 2000);
Check(reverseNav.Moves == 1 && reverseNav.Stops == 0, "reject late detour pointing backwards");
reverse.Go(new(20, 0, 0), end, risk, 16, 4500);
reverseNav.Pending.SetResult([new(20, 0, 0), new(45, 0, 22), end]);
reverse.Go(new(22, 0, 0), end, [], 16, 4600);
Check(reverseNav.Moves == 1 && reverseNav.Stops == 0, "ignore reroute after obstacle leaves");
var noPath = new FakeNav { Ready = true };
var empty = new Travel(noPath);
for (int i = 0; i < 3; i++)
{
    empty.Go(zero, end, [], 0, i * 1500);
    noPath.Pending.SetResult([]);
    ok = empty.Go(zero, end, [], 0, i * 1500 + 80);
}
Check(!ok && noPath.Moves == 0, "empty routes capped");

var modeLog = new List<Mode>();
var manual = new Rotation(modeLog.Add) { Manual = true };
for (int i = 0; i < 600; i++) manual.Track(i % 30 < 25, true, false, i * 100);
Check(modeLog.SequenceEqual([Mode.Manual]), "Manual remains active through target changes and ID gaps");
manual.Manual = false;
manual.Field(true, 60000);
manual.Manual = true;
manual.Field(true, 60100);
manual.Set(Mode.Auto);
Check(modeLog.SequenceEqual([Mode.Manual, Mode.Henched, Mode.Manual, Mode.Auto]), "Manual to Henched and CE changes never insert Off");
Check((byte)Mode.Manual == 3 && (byte)Mode.Henched == 5 && (byte)Mode.Auto == 1, "RSR mode constants");
var defense = new Defense();
int defenses = 0;
bool Trigger() { defenses++; return true; }
defense.Update(true, true, 56, 100, 55, 0, Trigger);
defense.Update(false, true, 40, 100, 55, 100, Trigger);
defense.Update(true, false, 40, 100, 55, 200, Trigger);
defense.Update(true, true, 0, 100, 55, 300, Trigger);
Check(defenses == 0, "no defense request outside eligibility");
for (int i = 0; i < 150; i++) defense.Update(true, true, 55, 100, 55, 400 + i * 100, Trigger);
Check(defenses == 1, "one defense request in 15 seconds");
defense.Update(true, true, 30, 100, 55, 15400, Trigger);
Check(defenses == 2, "low HP defense re-arms without mode toggle");
defense.Update(true, true, 30, 100, 55, 30400, () => throw new Exception());
Check(defense.Status.Contains("실패"), "optional RSR error contained");
var boss = new FakePresets { Active = "Original" };
var dodge = new Dodge(boss);
Check(!dodge.Update(true, 30, false, 0), "vnavmesh retained for approach");
for (int i = 0; i < 20; i++) CheckYield(dodge.Update(true, i == 0 ? 4 : 20 + i % 5, false, 100 + i * 100));
Check(boss.History.SequenceEqual([Dodge.Name]), "no preset churn near approach boundary");
for (int i = 0; i < 60; i++) CheckYield(dodge.Update(true, 28, i < 20 || i >= 27, 2100 + i * 100));
Check(boss.History.SequenceEqual([Dodge.Name, Dodge.Evade]) && dodge.Avoiding, "two overlapping hazards, 700ms gap, no chase or preset reversal");
Check(dodge.Update(true, 3, false, 9100) && boss.Active == Dodge.Evade, "still holding after last unsafe frame");
Check(dodge.Update(true, 3, false, 9200) && boss.Active == Dodge.Name, "resume only after 1.2s of safety");
dodge.Release();
Check(boss.Active == "Original", "restore pre-combat preset");
boss.Active = null;
dodge.Update(true, 4, true, 10000);
dodge.Release();
Check(boss.Active == null, "release owned preset when none existed");
dodge.Update(true, 5, false, 11000);
boss.Active = "User";
dodge.Update(true, 5, false, 12500);
dodge.Release();
Check(boss.Active == "User", "preserve manual preset change");
boss.Disabled = true;
Check(!dodge.Update(true, 5, false, 13500) && boss.Active == "User", "honor BMR force disable");
dodge.Release(); boss.Available = false;
Check(!dodge.Update(true, 5, false, 15000), "fallback without BossMod");
foreach (var json in new[] { Dodge.Json, Dodge.AvoidJson })
{
    using var doc = System.Text.Json.JsonDocument.Parse(json);
    var modules = doc.RootElement.GetProperty("Modules");
    Check(!modules.TryGetProperty("BossMod.Autorotation.MiscAI.AutoTarget", out _) &&
        modules.TryGetProperty("BossMod.Autorotation.MiscAI.NormalMovement", out _), "movement preset has no target override");
}
Check(!Dodge.AvoidJson.Contains("StayCloseToTarget"), "avoidance removes return-to-hitbox goal");
Check(Activities.Ids(920, false).Count() + Activities.Ids(975, false).Count() == 58, "all skirmishes listed");
Check(Activities.Ids(920, true).Count() + Activities.Ids(975, true).Count() == 24, "all eligible CEs listed");
var visibleChoices = new[] { new Activity(1597, 1, "테스트"), new Activity(1607, 2, "테스트"), new Activity(1598, 1, "기타") };
var disabled = new HashSet<ushort> { 1607 };
Activities.SetAll(disabled, visibleChoices.Where(x => x.Matches(1, "테스")), false);
Check(disabled.SetEquals([1597, 1607]), "select none affects only filtered area and name");
Activities.SetAll(disabled, visibleChoices.Where(x => x.Matches(0, "#1597")), true);
Check(disabled.SetEquals([1607]), "enable only visible IDs, preserve old exclusions");
Check(Activities.Preferred(975, 3664)?.Name == 3665 && Activities.Preferred(920, 3531)?.Name == 3531, "remember camps, skip base");
List<Offer> openings = [new(1, "excluded", false, true, 5), new(2, "new", true, false, 40)];
Check(RecruitmentPlan.Choose(920, openings, 1, new HashSet<ushort> { 1 }).Id == 2, "exclude previously selected CE even when admission opens");
Check(RecruitmentPlan.Choose(920, openings, 1, new HashSet<ushort> { 1, 2 }).Id == 0, "all CEs disabled");
static void CheckYield(bool yielded) { if (!yielded) throw new Exception("competing vnavmesh movement"); }

Check(Arrival.Horizontal(new(0, 35, 0), new(3, 0, 4)) == 5, "use planar distance on sloped terrain");
Check(Arrival.Current(0, 1597) == 1597 && Arrival.Current(1598, 1597) == 1598, "use current FATE context if primary ID missing, never replace other ID");
Check(Arrival.Search(25, false, false, false) && !Arrival.Search(5, false, false, false), "continue to center after dismount, stop once near center");
Check(!Arrival.Search(25, true, false, false) && !Arrival.Search(25, false, true, false) && !Arrival.Search(25, false, false, true), "no center search while fighting, dodging or entering CE");
var approachTest = new Approach();
Check(!approachTest.NeedsPath(8, zero, 9, false, 0) && !approachTest.NeedsPath(8, zero, 9, false, 4400) && approachTest.NeedsPath(8, zero, 9, false, 4500), "stationary preset switches to approach after 4.5s");
Check(approachTest.NeedsPath(8, new(5, 0, 0), 4, false, 5100) && !approachTest.NeedsPath(8, new(5, 0, 0), 4, true, 5200), "fallback stays active until hazard");
Check(!approachTest.NeedsPath(8, zero, 4, false, 5400) && !approachTest.NeedsPath(8, new(2, 0, 0), 4, false, 9700) && !approachTest.NeedsPath(8, new(3, 0, 0), 4, false, 10000), "normal movement resets approach timeout");

class FakePresets : IPresets
{
    public List<string> History = new();
    public bool Disabled { get; set; }
    public bool Available { get; set; } = true;
    public string? Active { get; set; }
    public bool Ensure(string name, string json) => true;
    public bool Activate(string name) { History.Add(name); Active = name; return true; }
    public bool Clear() { Active = null; return true; }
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
