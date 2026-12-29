using EQOverwatch.Core.Experience;
using EQOverwatch.Core.Settings;
using Xunit;

namespace EQOverwatch.App.Tests;

public partial class MainViewModelTests
{
    private static ZemCandidate Candidate(string zone, ZoneHeat heat, params int[] levels) => new(zone, heat, levels.ToDictionary(l => l, _ => 2));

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
