// Minimal game SDK ports let the regression exercise the real production
// Conditions.cs method without loading Dalamud or calling a native game client.
namespace Dalamud.Game.ClientState.Objects.Types
{
    internal sealed record TestName(string TextValue);
    internal interface IGameObject
    {
        nint Address { get; }
        TestName Name { get; }
        ulong GameObjectId { get; }
    }
    internal sealed record TestGameObject(ulong GameObjectId, string Label) : IGameObject
    {
        public nint Address => (nint)GameObjectId;
        public TestName Name => new(Label);
    }
}

namespace FFXIVClientStructs.FFXIV.Client.Game.Object
{
    internal struct GameObject { public byte Unused; }
}

namespace FFXIVClientStructs.FFXIV.Client.Game
{
    internal static unsafe class ActionManager
    {
        public static bool TargetAllowed = true;
        public static uint RangeStatus = 565;
        public static int RangeQueries;
        public static bool CanUseActionOnTarget(uint id, Object.GameObject* target) => TargetAllowed;
        public static uint GetActionInRangeOrLoS(uint id, Object.GameObject* source, Object.GameObject* target)
        {
            RangeQueries++;
            return RangeStatus;
        }
    }
}

namespace Oracle.Services
{
    using Dalamud.Game.ClientState.Objects.Types;
    internal static class ReplayNativeTiming
    {
        public static ReplayActionTraits ActionTraits = new(58,0,false,true,false,false,false);
        public static ReplayActionTraits Traits(uint id) => ActionTraits;
    }
    internal static class PluginServices
    {
        internal sealed class TestObjectTable { public IGameObject? LocalPlayer = new TestGameObject(999,"Player"); }
        public static readonly TestObjectTable ObjectTable = new();
    }
    internal static class I18n
    {
        public static string Get(string key) => key;
        public static string Format(string key, params object?[] args) => key + ":" + string.Join(",",args);
    }
    internal static class ActionLookup { public static string GetName(uint id) => id.ToString(); }

    internal sealed unsafe partial class LogMimicService
    {
        internal static string? CheckProductionTarget(uint id, IGameObject target) => AttackTargetBlockReason(id,target);
        internal bool RequestProductionInput(string cue, uint id, IGameObject target, Func<bool> nativeRequest)
        {
            if (AttackTargetBlockReason(id,target) != null) return false;
            return _nativeInput.Submit(cue,id,target.GameObjectId,nativeRequest);
        }
        internal bool ProductionRejected(string cue, uint id, ulong targetId) => _nativeInput.Rejected(cue,id,targetId);
    }
}
