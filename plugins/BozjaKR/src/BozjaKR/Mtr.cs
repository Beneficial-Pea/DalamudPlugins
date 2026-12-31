using System.Numerics;
using Dalamud.Plugin.Ipc;
using MeshStatus = (uint Territory, bool Ground, bool Flight, bool Jumps, bool Building, float Progress);
namespace BozjaKR;

// Direct MappingTheRealm IPC. Only send a route after Travel has checked every
// segment against the current pack and any pull limits. No world travel here.
sealed partial class Services
{
    readonly ICallGateSubscriber<bool> ready = api.GetIpcSubscriber<bool>("MappingTheRealm.IsReady");
    readonly ICallGateSubscriber<MeshStatus> mesh = api.GetIpcSubscriber<MeshStatus>("MappingTheRealm.GetMeshStatus");
    readonly ICallGateSubscriber<bool> busy = api.GetIpcSubscriber<bool>("MappingTheRealm.IsPathing");
    readonly ICallGateSubscriber<bool> mine = api.GetIpcSubscriber<bool>("MappingTheRealm.IsPathingForCaller");
    readonly ICallGateSubscriber<Vector3,Vector3,bool,CancellationToken,Task<Vector3[]>> calculate =
        api.GetIpcSubscriber<Vector3,Vector3,bool,CancellationToken,Task<Vector3[]>>("MappingTheRealm.CalculatePath");
    readonly ICallGateSubscriber<Vector3,float,float,Vector3?> nearest =
        api.GetIpcSubscriber<Vector3,float,float,Vector3?>("MappingTheRealm.GetNearestPointOnMesh");
    readonly ICallGateSubscriber<Vector3,bool,float,Vector3?> floor =
        api.GetIpcSubscriber<Vector3,bool,float,Vector3?>("MappingTheRealm.GetFloor");
    readonly ICallGateSubscriber<Vector3[],bool,Task> follow = api.GetIpcSubscriber<Vector3[],bool,Task>("MappingTheRealm.MoveAlongPath");
    readonly ICallGateSubscriber<object> stop = api.GetIpcSubscriber<object>("MappingTheRealm.Stop");

    public string MissingMtr => !ready.HasFunction ? "MappingTheRealm 설치 및 활성화 필요" :
        !(mesh.HasFunction && busy.HasFunction && mine.HasFunction && calculate.HasFunction &&
          nearest.HasFunction && floor.HasFunction && follow.HasFunction && stop.HasAction)
            ? "MappingTheRealm 업데이트 필요 · 이동 기능 누락" : "";

    Task? movement;
    bool stopping;
    public string NavigationStatus { get; private set; } = "MTR · 지형 준비 중";
    public bool Ready
    {
        get
        {
            if (!ready.HasFunction || !ready.InvokeFunc()) { NavigationStatus = "MTR · 연결 대기"; return false; }
            var status = mesh.InvokeFunc();
            if (!status.Ground || status.Territory != zone())
            {
                NavigationStatus = status.Building && status.Progress is >= 0 and <= 1
                    ? $"MTR · 지형 생성 중 {status.Progress * 100:0}%" : "MTR · 현재 지역 지형 준비 중";
                return false;
            }
            if (stopping && movement is { IsCompleted: false })
            { NavigationStatus = "MTR · 이전 경로 종료 중"; return false; }
            if (busy.InvokeFunc() && !mine.InvokeFunc())
            { NavigationStatus = "MTR · 다른 이동이 끝날 때까지 대기"; return false; }
            NavigationStatus = "MTR · 이동 준비 완료";
            return true;
        }
    }
    public bool HasFarmGround => nearest.HasFunction;
    public Vector3? FarmGround(Vector3 p) => nearest.InvokeFunc(p,16f,120f);
    public Vector3? Snap(Vector3 p) => nearest.InvokeFunc(p,2f,8f);

    // MTR rejects overlapping routes. Prefetch the continuation but
    // leave the running leg alone until the character reaches the turn.
    public bool CanExtendWhileMoving => false;
    // MTR exposes a task, not the follower's waypoint list. Keep a private
    // copy and retire only the prefix actually passed by the local player.
    public List<Vector3> Path { get; } = [];
    public bool Running => !stopping && movement is { IsCompleted: false };
    public void Observe(Vector3 from)
    {
        if (!Running) { Path.Clear(); return; }
        int passed = 0;
        while (passed + 1 < Path.Count)
        {
            var a = Path[passed];
            var edge = Path[passed+1] - a;
            float along = Vector3.Dot(from-a,edge);
            if (Vector3.DistanceSquared(from,a) > 2.25f &&
                (along < 0 || edge.LengthSquared() < .001f ||
                 Vector3.DistanceSquared(from,a+edge*Math.Min(1,along/edge.LengthSquared())) > 2.25f)) break;
            ++passed;
        }
        if (passed > 0) Path.RemoveRange(0,passed);
    }
    public void Stop()
    {
        Path.Clear();
        if (!Running) return;
        stopping = true;
        // MTR scopes Stop to the calling plugin, including a route still starting.
        if (stop.HasAction) stop.InvokeAction();
    }
    public bool Move(List<Vector3> route)
    {
        // MoveAlongPath rejects overlapping requests. Stop once, then let
        // Travel recheck the replacement on the next tick after release.
        if (Running) Stop();
        if (!Ready) return false;
        var task = follow.InvokeFunc(route.ToArray(),false);
        stopping = false;
        movement = task;
        Path.Clear();
        Path.AddRange(route);
        _ = task.ContinueWith(t => { _ = t.Exception; },CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,TaskScheduler.Default);
        return true;
    }

    public async Task<List<Vector3>> Query(Vector3 from, Vector3 dest, Vector3? avoid, float radius)
    {
        // MTR has no per-query monster exclusion. Never write persistent
        // avoidance zones. Travel validates this answer and queries each bend.
        using var timeout = new CancellationTokenSource(avoid.HasValue ? 1000 : 1800);
        var points = await calculate.InvokeFunc(from,dest,false,timeout.Token).ConfigureAwait(false);
        return new(points);
    }
}
