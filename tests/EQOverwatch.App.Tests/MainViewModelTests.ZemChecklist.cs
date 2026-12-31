using EQOverwatch.Core.Experience;
using EQOverwatch.Core.Settings;
using Xunit;

namespace EQOverwatch.App.Tests;

public partial class MainViewModelTests
{
    private static ZemCandidate Candidate(string zone, ZoneHeat heat, params int[] levels) => new(zone, heat, levels.ToDictionary(l => l, _ => 2), 8, 0);

    [Fact]
    public void The_checklist_puts_hot_zones_first_then_the_linking_zone_and_favors_shared_mob_levels()
    {
        var cells = new[] { 77, 78, 79 }.SelectMany(m => new[] { "Test Link", "Test Known" }.Select(z => new ExpCell("bristle", "you", 79, m, z, ZoneHeat.Normal, 6, 0.2, true)))
            .Append(new ExpCell("bristle", "you", 78, 78, "Test Link", ZoneHeat.Normal, 6, 0.2, true)).Append(new ExpCell("bristle", "you", 78, 78, "Test Third", ZoneHeat.Normal, 6, 0.2, true)).ToList();
        List<ZemZoneSettings> plan = ZemChecklist.Plan(80, new[]
        {
            Candidate("Test Known", ZoneHeat.Normal, 78, 80, 81), Candidate("Test Link", ZoneHeat.Normal, 76, 78, 80, 81), Candidate("Test Hot", ZoneHeat.Hot, 79, 80, 81, 82, 83),
            Candidate("Test New", ZoneHeat.Normal, 80, 81), Candidate("Test Maybe", ZoneHeat.Unknown, 80, 81), Candidate("Test Thin", ZoneHeat.Normal, 80), Candidate("Test Far", ZoneHeat.Normal, 60, 61),
        }, ExpByLevel.Fit(cells), new Dictionary<(string, ZoneHeat, int), int>());

        Assert.Equal(new[] { "Test Hot", "Test Link", "Test New" }, plan.Select(z => z.Zone));
        Assert.Equal(new[] { true, true, false }, plan.Select(z => z.Again));
        Assert.Equal(new[] { 80, 81 }, plan[2].MobLevels);
        Assert.Equal(new[] { 80, 81 }, plan[1].MobLevels); // 76 and 78 are in no other zone here
        Assert.Contains(80, plan[0].MobLevels);
        Assert.Contains(81, plan[0].MobLevels);
    }

    [Fact]
    public void Every_zone_shares_a_mob_level_with_the_linking_one()
    {
        List<ZemZoneSettings> plan = ZemChecklist.Plan(80, new[]
        {
            Candidate("Test High", ZoneHeat.Hot, 79, 80, 81, 82, 83), Candidate("Test Low", ZoneHeat.Hot, 76, 77, 78), Candidate("Test Link", ZoneHeat.Normal, 76, 77, 78, 79, 80, 81, 82, 83),
        }, ZoneModifiers.None, new Dictionary<(string, ZoneHeat, int), int> { [("test high", ZoneHeat.Hot, 82)] = 5 });
        List<int> link = plan.Single(z => z.Zone == "Test Link").MobLevels;
        Assert.Equal(new[] { "Test High", "Test Low", "Test Link" }, plan.Select(z => z.Zone));
        Assert.Contains(82, link);
        Assert.All(plan, z => Assert.NotEmpty(z.MobLevels.Intersect(link)));
        Assert.All(plan, z => Assert.All(z.MobLevels, m => Assert.True(plan.Count(o => o.MobLevels.Contains(m)) > 1)));
    }

    [Fact]
    public void A_zone_with_few_mobs_is_only_picked_while_hot_or_when_players_level_there()
    {
        ZemCandidate Few(string zone, ZoneHeat heat, int kills) => Candidate(zone, heat, 36, 37, 41) with { Kinds = 2, Kills = kills };
        var candidates = new[] { Few("Test Bare", ZoneHeat.Normal, 99), Few("Test Hot", ZoneHeat.Hot, 0), Few("Test Busy", ZoneHeat.Normal, 100), Candidate("Test Full", ZoneHeat.Normal, 36, 37, 41) };
        var none = new Dictionary<(string, ZoneHeat, int), int>();
        Assert.Equal(new[] { "Test Hot", "Test Busy", "Test Full" }, ZemChecklist.Plan(40, candidates, ZoneModifiers.None, none).Select(z => z.Zone));

        // A busy zone that shares fewer mob levels compares worse than a quieter one that shares them all.
        var wide = new[] { 36, 37, 38, 39, 40, 41, 42, 43 };
        var overlap = new[] { Candidate("Test Link", ZoneHeat.Normal, wide) with { Kills = 1300 }, Candidate("Test High", ZoneHeat.Normal, 39, 40, 41, 42, 43) with { Kills = 900 }, Candidate("Test Wide", ZoneHeat.Normal, wide) with { Kills = 500 } };
        Assert.Equal(new[] { "Test Link", "Test Wide", "Test High" }, ZemChecklist.Plan(40, overlap, ZoneModifiers.None, none).Select(z => z.Zone));

        // The busiest come first, but a zone that was begun keeps its place.
        var many = Enumerable.Range(1, 6).Select(i => Candidate("Test " + i, ZoneHeat.Normal, 36, 37, 41) with { Kills = i * 100 }).ToArray();
        Assert.Equal(new[] { "Test 6", "Test 5", "Test 4", "Test 3" }, ZemChecklist.Plan(40, many, ZoneModifiers.None, none).Select(z => z.Zone));
        Assert.Equal(new[] { "Test 6", "Test 1", "Test 5", "Test 4" },
            ZemChecklist.Plan(40, many, ZoneModifiers.None, none, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "test 1", "Test Bare" }).Select(z => z.Zone));
    }

    [Theory]
    [InlineData(120, new[] { 40, 50, 55, 60, 65, 70, 75, 80, 85 })] // Vaniki's own answer, 2026-12-30
    [InlineData(60, new[] { 40, 50, 55, 60 })]
    [InlineData(50, new[] { 40, 50 })]
    [InlineData(40, new[] { 40 })]
    [InlineData(35, new[] { 35 })]
    public void Only_the_levels_the_priest_offers_are_listed(int cap, int[] levels) => Assert.Equal(levels, ZemChecklist.PriestLevels(cap));

    [Fact]
    public void A_zone_counts_all_its_kills_whatever_the_mob_level()
    {
        var kills = new Dictionary<(string, ZoneHeat, int), int>
        {
            [("test hot", ZoneHeat.Hot, 55)] = 1, [("test hot", ZoneHeat.Hot, 41)] = 3, [("test hot", ZoneHeat.Hot, 34)] = 6,
            [("test hot", ZoneHeat.Normal, 40)] = 9, [("test other", ZoneHeat.Hot, 40)] = 9,
        };
        (int count, IReadOnlyList<int> levels) = ZemChecklist.InZone(kills, "Test Hot", hot: true);
        Assert.Equal(10, count);
        Assert.Equal(ZemChecklist.Kills, count);
        Assert.Equal(new[] { 34, 41, 55 }, levels);
        Assert.Equal(0, ZemChecklist.InZone(kills, "Test Cold", hot: false).Kills);
    }

    [Fact]
    public void Only_kills_at_the_level_and_heat_count()
    {
        int day = new DateOnly(2026, 12, 20).DayNumber;
        DayKillRow Row(int level, int d, int kills) => new("bristle", "Tester", new DayKill(level, 80, "Test Hot", 5, d), kills, kills * 0.3);
        var kills = ZemChecklist.Count(new[] { Row(80, day, 2), Row(80, day - 30, 4), Row(81, day, 9), Row(80, day + 1, 7) }, "bristle", 80,
            (_, _, d) => d >= day ? ZoneHeat.Hot : ZoneHeat.Normal, (_, _, d) => d == day + 1);
        Assert.Equal(2, kills[("test hot", ZoneHeat.Hot, 80)]);
        Assert.Equal(4, kills[("test hot", ZoneHeat.Normal, 80)]);
        Assert.Equal(2, kills.Count);
    }
}
