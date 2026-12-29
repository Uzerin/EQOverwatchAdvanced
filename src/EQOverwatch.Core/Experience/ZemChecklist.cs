using EQOverwatch.Core.Settings;

namespace EQOverwatch.Core.Experience;

/// <summary>A zone that can be on the checklist: how many normal mobs it has at each level.</summary>
public sealed record ZemCandidate(string Zone, ZoneHeat Heat, IReadOnlyDictionary<int, int> MobsByLevel);

/// <summary>Picks the zones and mob levels whose kills say the most about the zones' experience modifiers.</summary>
public static class ZemChecklist
{
    /// <summary>Kills per zone and mob level.</summary>
    public const int Kills = ExpByLevel.KillsNeeded;

    /// <summary>Mob levels per zone.</summary>
    public const int LevelsPerZone = ExpByLevel.MatchupsNeeded;

    /// <summary>Zones beside the hot ones and the linking one.</summary>
    public const int OtherZones = 3;

    private const int HotZones = 3;

    /// <summary>The mob levels that suit a character level: light blue to yellow.</summary>
    public static (int Low, int High) MobLevels(int level) => (Math.Max(1, level - 4), level + 3);

    /// <summary>
    /// The hot zones first, then the zone that links the others best, then zones without a modifier (hot ones before the last update
    /// first: their normal modifier is what the hot zone bonus is worked out from).
    /// </summary>
    /// <param name="level">The character level the kills are made at.</param>
    /// <param name="kills">Kills already made at that level per zone, heat and mob level.</param>
    public static List<ZemZoneSettings> Plan(int level, IEnumerable<ZemCandidate> candidates, ZoneModifiers fit, IReadOnlyDictionary<(string Zone, ZoneHeat Heat, int MobLevel), int> kills)
    {
        (int low, int high) = MobLevels(level);
        List<ZemCandidate> usable = candidates.Where(c => c.Heat != ZoneHeat.Unknown && Enumerable.Range(low, high - low + 1).Count(c.MobsByLevel.ContainsKey) >= 2).ToList();
        int Mobs(ZemCandidate c) => c.MobsByLevel.Where(l => l.Key >= low && l.Key <= high).Sum(l => l.Value);
        bool Known(ZemCandidate c) => fit.Of(c.Zone, c.Heat) is { Known: true };
        List<ZemCandidate> hot = usable.Where(c => c.Heat == ZoneHeat.Hot).OrderByDescending(Mobs).ThenBy(c => c.Zone, StringComparer.OrdinalIgnoreCase).Take(HotZones).ToList();
        List<ZemCandidate> normal = usable.Where(c => c.Heat == ZoneHeat.Normal).ToList();
        int[] Levels(ZemCandidate c) => Enumerable.Range(low, high - low + 1).Where(c.MobsByLevel.ContainsKey).ToArray();
        ZemCandidate? link = normal.OrderByDescending(c => hot.Count(h => Levels(h).Intersect(Levels(c)).Any()))
            .ThenByDescending(c => fit.Of(c.Zone, ZoneHeat.Normal) is { Linked: true } z ? z.Matchups : 0).ThenByDescending(Mobs)
            .ThenBy(c => c.Zone, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
        if (link is null)
        {
            return new List<ZemZoneSettings>(); // nothing to compare the zones with
        }

        int Shared(ZemCandidate c) => Levels(c).Intersect(Levels(link)).Count();
        List<ZemCandidate> others = normal.Where(c => c != link && !Known(c) && Shared(c) > 0).OrderByDescending(c => fit.Of(c.Zone, ZoneHeat.Hot) is { Known: true })
            .ThenByDescending(c => Math.Min(Shared(c), LevelsPerZone)).ThenByDescending(Mobs).ThenBy(c => c.Zone, StringComparer.OrdinalIgnoreCase).Take(OtherZones).ToList();
        List<ZemCandidate> rest = hot.Where(c => Shared(c) > 0).Concat(others).ToList();

        // The linking zone's mob levels come first: each one is picked for the zones that share the fewest with it so far, and one where
        // kills were already made before one without.
        bool Begun(int mob) => kills.Any(k => k.Key.MobLevel == mob && k.Value > 0);
        var linking = new List<int>();
        while (linking.Count < LevelsPerZone && Levels(link).Except(linking).ToList() is { Count: > 0 } left)
        {
            double Worth(int mob) => rest.Where(c => c.MobsByLevel.ContainsKey(mob)).Sum(c => Math.Pow(0.25, linking.Count(c.MobsByLevel.ContainsKey))) + (Begun(mob) ? 0.2 : 0);
            linking.Add(left.OrderByDescending(Worth).ThenBy(m => Math.Abs(m - level)).ThenBy(m => m).First());
        }

        // The others take those, then levels they share with each other: a level only one zone has says nothing.
        List<ZemZoneSettings> plan = hot.Where(rest.Contains).Append(link).Concat(others).Select(c => new ZemZoneSettings
        {
            Zone = c.Zone, Hot = c.Heat == ZoneHeat.Hot, Again = c.Heat == ZoneHeat.Hot || c == link,
            MobLevels = c == link ? linking.Order().ToList() : Levels(c).Where(m => linking.Contains(m) || rest.Any(o => o != c && o.MobsByLevel.ContainsKey(m)))
                .OrderByDescending(linking.Contains).ThenByDescending(m => rest.Count(o => o.MobsByLevel.ContainsKey(m))).ThenByDescending(Begun).ThenBy(m => Math.Abs(m - level)).ThenBy(m => m)
                .Take(LevelsPerZone).Order().ToList(),
        }).ToList();
        foreach (ZemZoneSettings zone in plan)
        {
            zone.MobLevels = zone.MobLevels.Where(m => plan.Count(z => z.MobLevels.Contains(m)) > 1).ToList();
        }

        return plan.Where(z => z.MobLevels.Count > 0).ToList();
    }

    /// <summary>The kills that count, per zone, heat and mob level, at one character level on one server.</summary>
    public static Dictionary<(string Zone, ZoneHeat Heat, int MobLevel), int> Count(IEnumerable<DayKillRow> rows, string server, int level,
        Func<string, string, int, ZoneHeat> heat, Func<string, string, int, bool> skip)
    {
        var kills = new Dictionary<(string, ZoneHeat, int), int>();
        foreach (DayKillRow r in ExpByLevel.WithoutOddDays(rows.Where(r => r.Server.Equals(server, StringComparison.OrdinalIgnoreCase)).ToList()))
        {
            if (r.Kill.Level == level && !skip(r.Server, r.Kill.Zone, r.Kill.Day))
            {
                var id = (r.Kill.Zone.ToLowerInvariant(), heat(r.Server, r.Kill.Zone, r.Kill.Day), r.Kill.MobLevel);
                kills[id] = kills.GetValueOrDefault(id) + r.Kills;
            }
        }

        return kills;
    }
}
