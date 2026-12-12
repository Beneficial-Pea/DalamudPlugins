using System.Numerics;
using Dalamud.Plugin;
namespace BozjaKR;

sealed class Services(IDalamudPluginInterface api) : INavigation
{
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<byte, object> rotate = api.GetIpcSubscriber<byte, object>("RotationSolverReborn.ChangeOperatingMode");
    public string Check(bool avoid)
    {
        List<string> missing = [];
        if (!rotate.HasAction) missing.Add("RSR ChangeOperatingMode");
        if (!api.GetIpcSubscriber<uint, bool>("Lifestream.AethernetTeleportByPlaceNameId").HasFunction) missing.Add("Lifestream");
        if (!api.GetIpcSubscriber<bool>("vnavmesh.Nav.IsReady").HasFunction ||
           !api.GetIpcSubscriber<Vector3, Vector3, bool, Task<List<Vector3>>>("vnavmesh.Nav.Pathfind").HasFunction ||
           !api.GetIpcSubscriber<bool>("vnavmesh.Path.IsRunning").HasFunction ||
           !api.GetIpcSubscriber<List<Vector3>>("vnavmesh.Path.ListWaypoints").HasFunction ||
           !api.GetIpcSubscriber<List<Vector3>, bool, object>("vnavmesh.Path.MoveTo").HasAction ||
           !api.GetIpcSubscriber<object>("vnavmesh.Path.Stop").HasAction) missing.Add("vnavmesh");
        if (avoid && !api.GetIpcSubscriber<Vector3, Vector3, bool, Vector3, float, Task<List<Vector3>>>("vnavmesh.Nav.PathfindAvoid").HasFunction) missing.Add("vnavmesh 우회 기능");
        return string.Join(", ", missing);
    }
    public void SetRotation(Mode m) => rotate.InvokeAction((byte)m);
    public bool Teleport(uint id) => api.GetIpcSubscriber<uint, bool>("Lifestream.AethernetTeleportByPlaceNameId").InvokeFunc(id);
    public bool Ready => api.GetIpcSubscriber<bool>("vnavmesh.Nav.IsReady").InvokeFunc();
    public bool Running => api.GetIpcSubscriber<bool>("vnavmesh.Path.IsRunning").InvokeFunc();
    public List<Vector3> Path => api.GetIpcSubscriber<List<Vector3>>("vnavmesh.Path.ListWaypoints").InvokeFunc();
    public void Stop() => api.GetIpcSubscriber<object>("vnavmesh.Path.Stop").InvokeAction();
    public void Move(List<Vector3> route) => api.GetIpcSubscriber<List<Vector3>, bool, object>("vnavmesh.Path.MoveTo").InvokeAction(route, false);
    public Task<List<Vector3>> Query(Vector3 from, Vector3 dest, Vector3? avoid, float radius) => avoid is Vector3 center
        ? api.GetIpcSubscriber<Vector3, Vector3, bool, Vector3, float, Task<List<Vector3>>>("vnavmesh.Nav.PathfindAvoid").InvokeFunc(from, dest, false, center, radius)
        : api.GetIpcSubscriber<Vector3, Vector3, bool, Task<List<Vector3>>>("vnavmesh.Nav.Pathfind").InvokeFunc(from, dest, false);
}
