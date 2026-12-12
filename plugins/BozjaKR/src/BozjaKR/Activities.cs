namespace BozjaKR;

internal readonly record struct Activity(ushort Id, int Area, string Name)
{
    public bool Matches(int area, string filter) => (area == 0 || Area == area) &&
        (filter.Length == 0 || Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            Id.ToString().Contains(filter.TrimStart('#'), StringComparison.Ordinal));
}
internal static class Activities
{
    public static IEnumerable<ushort> Ids(uint territory, bool ce)
    {
        (int first, int last) = (territory, ce) switch
        {
            (920, false) => (1597, 1628),
            (975, false) => (1717, 1742),
            (920, true) => (1, 15),
            (975, true) => (17, 31),
            _ => (0, -1)
        };
        for (int i = first; i <= last; i++)
            if ((ce ? Sector.Ce(territory, i) : Sector.Fate(territory, i)) > 0) yield return (ushort)i;
    }
    public static bool Toggle(HashSet<ushort> disabled, ushort id, bool enabled)
        => enabled ? disabled.Remove(id) : disabled.Add(id);
    public static bool SetAll(HashSet<ushort> disabled, IEnumerable<Activity> visible, bool enabled)
    {
        bool changed = false;
        foreach (var row in visible) changed |= Toggle(disabled, row.Id, enabled);
        return changed;
    }
    public static Rules.Pad? Preferred(uint zone, uint stored)
    {
        var valid = Rules.Pads(zone).Where(p => p.Area > 0);
        return valid.FirstOrDefault(p => p.Name == stored) ?? valid.FirstOrDefault();
    }
}
