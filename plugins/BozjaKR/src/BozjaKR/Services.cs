using System.Numerics;
using Dalamud.Plugin;
namespace BozjaKR;

sealed partial class Services(IDalamudPluginInterface api, Func<uint> zone) : INavigation
{
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<byte, object> rotate = api.GetIpcSubscriber<byte, object>("RotationSolverReborn.ChangeOperatingMode");
    public string Check()
    {
        List<string> missing = [];
        if (!rotate.HasAction) missing.Add("RSR ChangeOperatingMode");
        if (!api.GetIpcSubscriber<uint, bool>("Lifestream.AethernetTeleportByPlaceNameId").HasFunction) missing.Add("Lifestream");
        if (MissingMtr is { Length: > 0 } missingMtr) missing.Add(missingMtr);
        return string.Join(", ", missing);
    }
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<byte, byte, byte, byte, byte, object> manual = api.GetIpcSubscriber<byte, byte, byte, byte, byte, object>("RotationSolverReborn.ChangeOperatingModeWithOverrides");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<byte, float, object> defense = api.GetIpcSubscriber<byte, float, object>("RotationSolverReborn.TriggerSpecialStateWithDuration");
    public bool HasDefense => defense.HasAction;
    public bool HasOverrides => manual.HasAction;
    public bool RequestDefense()
    {
        if (!HasDefense) return false;
        defense.InvokeAction(Defense.DefenseSingle, 3f);
        return true;
    }
    public void SetRotation(Mode m)
    {
        // Manual, all attackable, no free targeting or automatic combat-end cancel. Leave NPC healing unchanged.
        if (m == Mode.Manual && HasOverrides) manual.InvokeAction((byte)m, 0, 1, 1, 0);
        else rotate.InvokeAction((byte)m);
    }
    // Bozjan Southern Front map 606, X 25.1 Y 15.0, scale 100, offsets -127/-424.
    public Vector3? Resolve1617()
    {
        try
        {
            if (!floor.HasFunction) return null;
            Vector3 point = new((25.1f - 1) * 2048 / 41 - 1024 + 127, 1024, (15f - 1) * 2048 / 41 - 1024 + 424);
            var found = floor.InvokeFunc(point, false, 6f);
            return found is Vector3 hit && Arrival.Horizontal(point, hit) <= 8 ? hit : null;
        }
        catch { return null; }
    }
    public bool TransferBusy()
    {
        var busy = api.GetIpcSubscriber<bool>("Lifestream.IsBusy");
        return busy.HasFunction && busy.InvokeFunc();
    }
    public bool Teleport(uint id) => api.GetIpcSubscriber<uint, bool>("Lifestream.AethernetTeleportByPlaceNameId").InvokeFunc(id);
}

sealed class Presets(IDalamudPluginInterface api) : IPresets
{
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<string, string?> get = api.GetIpcSubscriber<string, string?>("BossMod.Presets.Get");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<string, bool, bool> create = api.GetIpcSubscriber<string, bool, bool>("BossMod.Presets.Create");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<string, bool> set = api.GetIpcSubscriber<string, bool>("BossMod.Presets.SetActive");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<string?> active = api.GetIpcSubscriber<string?>("BossMod.Presets.GetActive");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<bool> clear = api.GetIpcSubscriber<bool>("BossMod.Presets.ClearActive");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<bool> disabled = api.GetIpcSubscriber<bool>("BossMod.Presets.GetForceDisabled");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<int> zones = api.GetIpcSubscriber<int>("BossMod.Hints.ForbiddenZonesCount");
    readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<Vector3, bool> safe = api.GetIpcSubscriber<Vector3, bool>("BossMod.Hints.IsPositionSafe");
    public bool HasHints => zones.HasFunction && safe.HasFunction;
    public bool ClearRally(Vector3 pos,Vector3 goal)
    {
        try
        {
            if (!HasHints || zones.InvokeFunc()==0) return true;
            return Footing.Hazard(pos,[goal],10,p=>safe.InvokeFunc(p))==null;
        }
        catch { return false; }
    }
    public Vector3? Hazard(Vector3 pos, Travel travel, Vector3? step, float lookahead)
    {
        try
        {
            if (!zones.HasFunction || zones.InvokeFunc() == 0 || !safe.HasFunction) return null;
            var route = travel.Ahead();
            if (route.Count == 0 && step.HasValue) route = [step.Value];
            return Footing.Hazard(pos, route, lookahead, point => safe.InvokeFunc(point));
        }
        catch { return null; }
    }
    public bool Available => get.HasFunction && create.HasFunction && set.HasFunction && active.HasFunction && clear.HasFunction;
    public bool Disabled => disabled.HasFunction && disabled.InvokeFunc();
    public string? Active => active.InvokeFunc();
    public bool Ensure(string name, string json) => get.InvokeFunc(name) != null || create.InvokeFunc(json, false);
    public bool Activate(string name) => set.InvokeFunc(name);
    public bool Clear() => clear.InvokeFunc();
}
