using Dalamud.Configuration;
namespace BozjaKR;

[Serializable]
public sealed class Options : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public float Radius = 16;
    public int Limit = 85, MinTime = 60;
    public bool Mount = true, Ce = true, Advance = true;
    public HashSet<ushort> Blocked = new();
    public HashSet<ushort> BlockedCes = new();
    public bool Farm, FocusChain;
    public HashSet<ushort> FarmChains = new();
    public Dictionary<ushort, FarmSpot> FarmSpots = new();
    public uint MountId;
    public uint SouthernCamp, ZadnorCamp;
    public bool Manual = true, Dodge = true, Defense = true;
    public int DefenseHp = 55;
    public bool ExchangeProofs;
    public bool OpenConfigOnEntry = true;
    public bool ShowCounters, Compact;
    public uint Camp(uint zone) => zone == 920 ? SouthernCamp : ZadnorCamp;
    public void Remember(uint zone, uint camp)
    {
        if (zone == 920) SouthernCamp = camp;
        if (zone == 975) ZadnorCamp = camp;
    }
}
