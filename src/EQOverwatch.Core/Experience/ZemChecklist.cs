using EQOverwatch.Core.Settings;

namespace EQOverwatch.Core.Experience;

/// <summary>A zone that can be on the checklist: how many normal mobs it has at each level.</summary>
/// <param name="Kinds">The different mobs near the level.</param>
/// <param name="Kills">What players killed there around the level.</param>
public sealed record ZemCandidate(string Zone, ZoneHeat Heat, IReadOnlyDictionary<int, int> MobsByLevel, int Kinds, int Kills)
{
    /// <summary>There is enough to kill: many kinds of mobs, or a place players level in.</summary>
    public bool HasSupply => Kinds >= ZemChecklist.KindsNeeded || Kills >= ZemChecklist.PlayerKillsNeeded;
}

/// <summary>Picks the zones and mob levels whose kills say the most about the zones' experience modifiers.</summary>
public static class ZemChecklist
{
    /// <summary>Kills per zone, of any mob level: the same kill gives the same experience each time, so a few are enough.</summary>
    public const int Kills = 10;

    /// <summary>Mob levels per zone that the zones are picked by.</summary>
    public const int LevelsPerZone = ExpByLevel.MatchupsNeeded;

    /// <summary>Zones beside the hot ones and the linking one.</summary>
    public const int OtherZones = 3;

    /// <summary>Kinds of mobs near the level, or <see cref="PlayerKillsNeeded"/>, before a zone that isn't hot is picked.</summary>
    public const int KindsNeeded = 8;

    public const int PlayerKillsNeeded = 100;

    /// <summary>Goes up when zones are picked in another way: lists made before are made again once.</summary>
    public const int PicksVersion = 2;

    private const int HotZones = 3;

    /// <summary>The levels the Priest of Discord offers: 40, 50, then every 5 to 85 (all it offered on Vaniki, whose cap is 120), none above the
    /// server's cap. Only the cap where it is below 40.</summary>
    public static IReadOnlyList<int> PriestLevels(int cap) =>
        cap < 40 ? new[] { cap } : Enumerable.Range(8, (Math.Min(cap, 85) / 5) - 7).Select(i => i * 5).Where(l => l != 45).ToList();

    /// <summary>The mob levels that suit a character level: light blue to yellow.</summary>
    public static (int Low, int High) MobLevels(int level) => (Math.Max(1, level - 4), level + 3);

    /// <summary>
    /// The hot zones first, then the zone that links the others best, then zones without a modifier (hot ones before the last update
    /// first: their normal modifier is what the hot zone bonus is worked out from).
    /// </summary>
    /// <param name="level">The character level the kills are made at.</param>
    /// <param name="kills">Kills already made at that level per zone, heat and mob level.</param>
    /// <param name="begun">Normal zones on the list so far that have kills: they stay when they have enough mobs.</param>
    public static List<ZemZoneSettings> Plan(int level, IEnumerable<ZemCandidate> candidates, ZoneModifiers fit, IReadOnlyDictionary<(string Zone, ZoneHeat Heat, int MobLevel), int> kills,
        IReadOnlySet<string>? begun = null)
    {
        (int low, int high) = MobLevels(level);
        List<ZemCandidate> usable = candidates.Where(c => c.Heat != ZoneHeat.Unknown && Enumerable.Range(low, high - low + 1).Count(c.MobsByLevel.ContainsKey) >= 2).ToList();
        int Mobs(ZemCandidate c) => c.MobsByLevel.Where(l => l.Key >= low && l.Key <= high).Sum(l => l.Value);
        bool Known(ZemCandidate c) => fit.Of(c.Zone, c.Heat) is { Known: true };
        List<ZemCandidate> hot = usable.Where(c => c.Heat == ZoneHeat.Hot).OrderByDescending(Mobs).ThenBy(c => c.Zone, StringComparer.OrdinalIgnoreCase).Take(HotZones).ToList();
        List<ZemCandidate> normal = usable.Where(c => c.Heat == ZoneHeat.Normal && c.HasSupply).ToList();
        int[] Levels(ZemCandidate c) => Enumerable.Range(low, high - low + 1).Where(c.MobsByLevel.ContainsKey).ToArray();
        ZemCandidate? link = normal.OrderByDescending(c => hot.Count(h => Levels(h).Intersect(Levels(c)).Any()))
            .ThenByDescending(c => fit.Of(c.Zone, ZoneHeat.Normal) is { Linked: true } z ? z.Matchups : 0).ThenByDescending(c => c.Kills).ThenByDescending(Mobs)
            .ThenBy(c => c.Zone, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
        if (link is null)
        {
            return new List<ZemZoneSettings>(); // nothing to compare the zones with
        }

        bool Started(ZemCandidate c) => begun?.Contains(c.Zone) == true;
        int Shared(ZemCandidate c) => Levels(c).Intersect(Levels(link)).Count();
        List<ZemCandidate> others = normal.Where(c => c != link && (Started(c) || !Known(c)) && Shared(c) > 0).OrderByDescending(Started).ThenByDescending(c => fit.Of(c.Zone, ZoneHeat.Hot) is { Known: true })
            .ThenByDescending(Shared).ThenByDescending(c => c.Kills).ThenByDescending(Mobs).ThenBy(c => c.Zone, StringComparer.OrdinalIgnoreCase).Take(OtherZones).ToList();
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

    /// <summary>A zone's kills, and the mob levels they were.</summary>
    public static (int Kills, IReadOnlyList<int> MobLevels) InZone(IReadOnlyDictionary<(string Zone, ZoneHeat Heat, int MobLevel), int> kills, string zone, bool hot)
    {
        string name = zone.ToLowerInvariant();
        ZoneHeat heat = hot ? ZoneHeat.Hot : ZoneHeat.Normal;
        var found = kills.Where(k => k.Key.Zone == name && k.Key.Heat == heat && k.Value > 0).ToList();
        return (found.Sum(k => k.Value), found.Select(k => k.Key.MobLevel).Order().ToList());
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
