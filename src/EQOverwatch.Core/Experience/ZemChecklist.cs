using EQOverwatch.Core.Leveling;

namespace EQOverwatch.Core.Experience;

/// <summary>A zone that can be on the checklist.</summary>
/// <param name="MobsByLevel">How many normal mobs it is known to have at each level.</param>
/// <param name="Kinds">The different mobs known.</param>
public sealed record ZemCandidate(string Zone, ZoneHeat Heat, IReadOnlyDictionary<int, int> MobsByLevel, int Kinds);

/// <summary>Where a zone is on the checklist.</summary>
/// <param name="Level">The character level to kill at; <see cref="ZemChecklist.AnyLevel"/> or <see cref="ZemChecklist.NoLevel"/>.</param>
/// <param name="HotLevel">The hot zone level whose rotation it is in; 0 for none.</param>
/// <param name="LinkTo">The other level this zone is also on the list for, so the two levels can be compared; 0 for none.</param>
/// <param name="Aim">The mob levels to go for.</param>
/// <param name="Estimate">The zone's level comes from its rough range, as too few of its mobs are known.</param>
public sealed record ZemEntry(string Zone, ZoneHeat Heat, int Level, int HotLevel, int LinkTo, IReadOnlyList<int> Aim, bool Estimate);

/// <summary>What was killed in a zone at one character level.</summary>
public sealed record ZemCount(int Level, int Kills, IReadOnlyList<int> MobLevels);

/// <summary>Your kills that can count for a zone's modifier, per zone (<see cref="ZemZones.Key"/>), heat, character level and mob level.</summary>
public sealed class ZemKills
{
    private readonly Dictionary<(string Zone, ZoneHeat Heat), Dictionary<int, SortedDictionary<int, int>>> _kills = new();

    public static ZemKills Empty { get; } = new();

    public void Add(string zone, ZoneHeat heat, int level, int mobLevel, int kills)
    {
        (string, ZoneHeat) id = (ZemZones.Key(zone), heat);
        if (!_kills.TryGetValue(id, out var levels))
        {
            _kills[id] = levels = new();
        }

        if (!levels.TryGetValue(level, out var mobs))
        {
            levels[level] = mobs = new();
        }

        mobs[mobLevel] = mobs.GetValueOrDefault(mobLevel) + kills;
    }

    /// <summary>The kills in a zone at a character level.</summary>
    public ZemCount At(string zone, ZoneHeat heat, int level) =>
        _kills.TryGetValue((ZemZones.Key(zone), heat), out var levels) && levels.TryGetValue(level, out var mobs)
            ? new ZemCount(level, mobs.Values.Sum(), mobs.Keys.ToList()) : new ZemCount(level, 0, Array.Empty<int>());

    /// <summary>The character levels with kills in a zone.</summary>
    public IEnumerable<int> Levels(string zone, ZoneHeat heat) =>
        _kills.TryGetValue((ZemZones.Key(zone), heat), out var levels) ? levels.Keys : Enumerable.Empty<int>();
}

/// <summary>Puts every zone under the character level whose kills there say the most about its experience modifier.</summary>
public static class ZemChecklist
{
    /// <summary>Kills per zone, of any mob level: the same kill gives the same experience each time, so a few are enough.</summary>
    public const int Kills = 10;

    /// <summary>Known mobs before a zone's own median is used instead of its rough range.</summary>
    public const int MobsForMedian = 3;

    /// <summary>How far your level should be above a zone's median mob, at least: lower mobs give less experience, so more kills fit in a level.</summary>
    public const int Above = 3;

    /// <summary>Level of a zone whose mobs follow the players' level.</summary>
    public const int AnyLevel = 0;

    /// <summary>Level of a zone nothing is known about.</summary>
    public const int NoLevel = -1;

    private const int AimLevels = 5;

    /// <summary>The character levels kills are made at: every 5, as the Priest of Discord offers 40, 50 and on to 85 (not 45), none above the
    /// server's cap. Only the cap where it is below 5.</summary>
    public static IReadOnlyList<int> Levels(int cap) =>
        cap < 5 ? new[] { cap } : Enumerable.Range(1, cap / 5).Select(i => i * 5).Where(IsLevel).ToList();

    /// <summary>True for a level kills are made at.</summary>
    public static bool IsLevel(int level) => level >= 5 && level % 5 == 0 && level != 45;

    /// <summary>True for a level the Priest of Discord changes you to.</summary>
    public static bool IsPriestLevel(int level) => level is 40 or (>= 50 and <= 85) && level % 5 == 0;

    /// <summary>The mob levels to go for at a character level: below you, but not so far that they stop giving experience.</summary>
    public static (int Low, int High) AimAt(int level) => (Math.Max(1, level - Above - Math.Max(2, level / 10)), Math.Max(1, level - Above));

    /// <summary>The level of a zone's typical mob, and whether that is only a rough guess; null when nothing is known.</summary>
    public static (double Level, bool Estimate)? MobLevelOf(ZemCandidate zone)
    {
        int all = zone.MobsByLevel.Values.Sum();
        if (zone.Kinds >= MobsForMedian && all > 0)
        {
            int seen = 0;
            return (zone.MobsByLevel.OrderBy(l => l.Key).First(l => (seen += l.Value) * 2 >= all).Key, false);
        }

        return ZemZones.RangeOf(zone.Zone) is { } range ? ((range.Low + range.High) / 2.0, true) : null;
    }

    /// <summary>
    /// Every zone with the level to kill there at: the lowest that is <see cref="Above"/> levels over its typical mob. A zone stays at a level
    /// where it has all its kills, or at the next level up or down where some were made. A zone that has mobs for two levels next to each
    /// other is on the list for both, as their zones can't be compared without one.
    /// </summary>
    public static List<ZemEntry> Plan(IReadOnlyList<int> levels, IEnumerable<ZemCandidate> candidates, ZemKills kills)
    {
        List<ZemCandidate> zones = candidates.OrderBy(c => c.Zone, StringComparer.OrdinalIgnoreCase).ToList();
        var placed = new List<(ZemCandidate Zone, int Level, bool Estimate)>();
        foreach (ZemCandidate zone in zones)
        {
            List<ZemCount> made = kills.Levels(zone.Zone, zone.Heat).Where(levels.Contains).Select(l => kills.At(zone.Zone, zone.Heat, l)).ToList();
            int done = made.Where(m => m.Kills >= Kills).OrderByDescending(m => m.Kills).Select(m => m.Level).FirstOrDefault();
            if (ZemZones.Scales(zone.Zone))
            {
                placed.Add((zone, AnyLevel, false));
                continue;
            }

            if (MobLevelOf(zone) is not { } mob)
            {
                placed.Add((zone, done > 0 ? done : NoLevel, false));
                continue;
            }

            int at = IndexOf(levels, l => l >= mob.Level + Above);
            int begun = made.Where(m => m.Kills > 0 && Math.Abs(IndexOf(levels, l => l == m.Level) - at) <= 1).OrderByDescending(m => m.Kills)
                .Select(m => m.Level).FirstOrDefault();
            placed.Add((zone, done > 0 ? done : begun > 0 ? begun : levels[at], mob.Estimate));
        }

        var plan = new List<ZemEntry>();
        var mobsAt = placed.Where(p => p.Level > 0).GroupBy(p => p.Level)
            .ToDictionary(g => g.Key, g => g.SelectMany(p => p.Zone.MobsByLevel.Keys).GroupBy(l => l).ToDictionary(l => l.Key, l => l.Count()));
        IReadOnlyList<int> Aim(ZemCandidate zone, int level)
        {
            (int low, int high) = AimAt(level);
            Dictionary<int, int> others = mobsAt.GetValueOrDefault(level) ?? new();
            return zone.MobsByLevel.Keys.Where(l => l >= low - 2 && l <= level + 3).OrderByDescending(l => l >= low && l <= high)
                .ThenByDescending(l => others.GetValueOrDefault(l)).ThenBy(l => l).Take(AimLevels).Order().ToList();
        }

        foreach ((ZemCandidate zone, int level, bool estimate) in placed)
        {
            plan.Add(new ZemEntry(zone.Zone, zone.Heat, level, HotLevelOf(zone.Zone), 0, level > 0 ? Aim(zone, level) : Array.Empty<int>(), estimate && level > 0));
        }

        foreach ((int lower, int upper) in Pairs(placed.Where(p => p.Level > 0).Select(p => p.Level).Distinct().Order().ToList()))
        {
            bool Fits(ZemCandidate zone, int level) => Aim(zone, level).Count >= 3;
            int Made(ZemCandidate zone, int level) => Math.Min(Kills, kills.At(zone.Zone, zone.Heat, level).Kills);
            var link = placed.Where(p => p.Level == lower || p.Level == upper).Select(p => (p.Zone, Own: p.Level, Other: p.Level == lower ? upper : lower))
                .Where(p => Made(p.Zone, p.Other) >= Kills || (p.Zone.Heat != ZoneHeat.Unknown && Fits(p.Zone, lower) && Fits(p.Zone, upper)))
                .OrderByDescending(p => Made(p.Zone, lower) + Made(p.Zone, upper)).ThenByDescending(p => p.Zone.Heat == ZoneHeat.Normal)
                .ThenByDescending(p => p.Zone.Kinds).ThenBy(p => p.Zone.Zone, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
            if (link.Zone is { } zone)
            {
                plan.Add(new ZemEntry(zone.Zone, zone.Heat, link.Other, HotLevelOf(zone.Zone), link.Own, Aim(zone, link.Other), false));
            }
            else if (placed.Where(p => p.Level == AnyLevel).Select(p => p.Zone).OrderByDescending(z => Made(z, lower) + Made(z, upper)).FirstOrDefault() is { } any)
            {
                plan.Add(new ZemEntry(any.Zone, any.Heat, lower, 0, upper, Array.Empty<int>(), false));
                plan.Add(new ZemEntry(any.Zone, any.Heat, upper, 0, lower, Array.Empty<int>(), false));
            }
        }

        return plan;
    }

    /// <summary>The hot zone level a zone is in the rotation of; 0 for none.</summary>
    public static int HotLevelOf(string zone) => HotZones.Levels.FirstOrDefault(l => HotZones.Match(l.Level, zone) is not null)?.Level ?? 0;

    /// <summary>The kills that count: made at one of the checklist's levels, outside bonus days, in a zone known to be hot or not.</summary>
    public static ZemKills Count(IEnumerable<ExpCell> cells, string? server = null)
    {
        var kills = new ZemKills();
        foreach (ExpCell c in cells)
        {
            if (IsLevel(c.Level) && c.Heat != ZoneHeat.Unknown && (server is null || c.Server.Equals(server, StringComparison.OrdinalIgnoreCase)))
            {
                kills.Add(c.Zone, c.Heat, c.Level, c.MobLevel, c.Kills);
            }
        }

        return kills;
    }

    private static IEnumerable<(int, int)> Pairs(List<int> levels) => levels.Zip(levels.Skip(1));

    private static int IndexOf(IReadOnlyList<int> levels, Func<int, bool> fits)
    {
        for (int i = 0; i < levels.Count; i++)
        {
            if (fits(levels[i]))
            {
                return i;
            }
        }

        return levels.Count - 1;
    }
}
