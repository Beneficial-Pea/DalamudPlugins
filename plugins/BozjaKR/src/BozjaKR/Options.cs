using Dalamud.Configuration;
namespace BozjaKR;

[Serializable]
public sealed class Options : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public float Radius = 16;
    public int Limit = 85, MinTime = 60;
    public bool Mount = true, Ce = true;
    public HashSet<ushort> Blocked = new();
}
