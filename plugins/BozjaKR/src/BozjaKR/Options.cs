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
    public bool JoinFarmChain;
    public int FarmSize = 4, FarmRadius = 22, FarmSeconds = 12, FarmMinHp = 65;
    public bool FarmRanged = true;
    public ushort SouthernFarm, ZadnorFarm;
    public ushort FarmChoice(uint zone) => zone == 920 ? SouthernFarm : ZadnorFarm;
    internal void SelectFarm(SummonChain chain, bool enabled)
    {
        chain.Select(FarmChains, enabled);
        if (!enabled && FarmChoice(chain.Zone) != chain.Ce) return;
        ushort id = enabled ? chain.Ce : (ushort)0;
        if (chain.Zone == 920) SouthernFarm = id;
        else ZadnorFarm = id;
    }
    public HashSet<ushort> FarmChains = new();
    public Dictionary<ushort, FarmSpot> FarmSpots = new();
    public uint MountId;
    public uint SouthernCamp, ZadnorCamp;
    public bool Manual = true, Dodge = true, Defense = true;
    public bool ReserveInterrupts = true;
    public int DefenseHp = 55;
    public bool ExchangeProofs;
    // Preserve the saved opt-out from 0.4.5–0.4.7. The entry window is now the main panel.
    public bool OpenConfigOnEntry = true;
    public bool ShowCounters, Compact;
    public uint Camp(uint zone) => zone == 920 ? SouthernCamp : ZadnorCamp;
    public void Remember(uint zone, uint camp)
    {
        if (zone == 920) SouthernCamp = camp;
        if (zone == 975) ZadnorCamp = camp;
    }
}
