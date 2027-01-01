using System.IO;
using System.Net.Http;
using System.Text.Json;
using EQOverwatch.App.Services;
using EQOverwatch.App.ViewModels;
using EQOverwatch.Core.Experience;
using EQOverwatch.Core.Settings;
using Xunit;

namespace EQOverwatch.App.Tests;

public partial class MainViewModelTests
{
    private static readonly int[] UpTo85 = ZemChecklist.Levels(85).ToArray();

    private static ZemCandidate Candidate(string zone, ZoneHeat heat, params int[] levels) => new(zone, heat, levels.ToDictionary(l => l, _ => 2), levels.Length * 2);

    private static ZemKills Killed(params (string Zone, ZoneHeat Heat, int Level, int Mob, int Kills)[] kills)
    {
        var all = new ZemKills();
        foreach (var k in kills)
        {
            all.Add(k.Zone, k.Heat, k.Level, k.Mob, k.Kills);
        }

        return all;
    }

    private static int LevelIn(List<ZemEntry> plan, string zone) => plan.Single(e => e.Zone == zone && e.LinkTo == 0).Level;

    [Theory]
    [InlineData(120, 23)]
    [InlineData(50, 9)]
    [InlineData(3, 1)]
    public void Checklist_levels_are_every_five_without_45(int cap, int count)
    {
        IReadOnlyList<int> levels = ZemChecklist.Levels(cap);
        Assert.Equal(count, levels.Count);
        Assert.DoesNotContain(45, levels);
        Assert.Equal(cap, levels[^1]);
    }

    [Fact]
    public void Zones_go_under_the_lowest_level_at_least_three_above_their_median_mob()
    {
        List<ZemEntry> plan = ZemChecklist.Plan(UpTo85, new[]
        {
            Candidate("Valdeholm", ZoneHeat.Hot, 74, 75, 76), Candidate("Test High", ZoneHeat.Normal, 78, 79, 80), Candidate("Test Top", ZoneHeat.Normal, 88, 89, 90),
            new ZemCandidate("Blackburrow", ZoneHeat.Normal, new Dictionary<int, int> { [60] = 2 }, 2), Candidate("Test Nothing", ZoneHeat.Normal), Candidate("Takish-Hiz: Within the Compact", ZoneHeat.Normal),
        }, ZemKills.Empty);
        Assert.Equal(80, LevelIn(plan, "Valdeholm"));
        Assert.Equal(80, plan.Single(e => e.Zone == "Valdeholm").HotLevel);
        Assert.Equal(85, LevelIn(plan, "Test High"));
        Assert.Equal(85, LevelIn(plan, "Test Top")); // none is high enough
        Assert.Equal(15, LevelIn(plan, "Blackburrow")); // two mobs say too little: its rough range is 5 to 15
        Assert.True(plan.Single(e => e.Zone == "Blackburrow" && e.LinkTo == 0).Estimate);
        Assert.Equal(ZemChecklist.NoLevel, LevelIn(plan, "Test Nothing"));
        Assert.Equal(ZemChecklist.AnyLevel, LevelIn(plan, "Takish-Hiz: Within the Compact"));
    }

    [Fact]
    public void A_zone_stays_where_its_kills_were_made()
    {
        var zones = new[] { Candidate("Test One", ZoneHeat.Normal, 74, 75, 76), Candidate("Test Two", ZoneHeat.Normal, 74, 75, 76), Candidate("Test Three", ZoneHeat.Normal, 74, 75, 76), Candidate("Test Hot", ZoneHeat.Hot, 74, 75, 76) };
        List<ZemEntry> plan = ZemChecklist.Plan(UpTo85, zones, Killed(("Test One", ZoneHeat.Normal, 65, 70, 10), ("Test Two", ZoneHeat.Normal, 75, 74, 2), ("Test Three", ZoneHeat.Normal, 60, 62, 3), ("Test Hot", ZoneHeat.Normal, 65, 70, 10)));
        Assert.Equal(65, LevelIn(plan, "Test One")); // done
        Assert.Equal(75, LevelIn(plan, "Test Two")); // begun one level lower
        Assert.Equal(80, LevelIn(plan, "Test Three")); // a few kills far below don't move it
        Assert.Equal(80, LevelIn(plan, "Test Hot")); // those were made while it wasn't hot
    }

    [Fact]
    public void Two_levels_next_to_each_other_share_a_zone()
    {
        List<ZemEntry> plan = ZemChecklist.Plan(UpTo85, new[] { Candidate("Test Low", ZoneHeat.Normal, 70, 71, 72), Candidate("Test Wide", ZoneHeat.Normal, 70, 71, 72, 73, 74, 75, 76, 77, 78) }, ZemKills.Empty);
        ZemEntry link = Assert.Single(plan, e => e.LinkTo > 0);
        Assert.Equal(("Test Wide", 75, 80), (link.Zone, link.Level, link.LinkTo));

        // Without such a zone, a dungeon that follows your level is done at both.
        plan = ZemChecklist.Plan(UpTo85, new[] { Candidate("Test Low", ZoneHeat.Normal, 50, 51, 52), Candidate("Test High", ZoneHeat.Normal, 75, 76, 77), Candidate("Takish-Hiz: Within the Compact", ZoneHeat.Normal) }, ZemKills.Empty);
        Assert.Equal(new[] { 55, 80 }, plan.Where(e => e.LinkTo > 0).Select(e => e.Level));
    }

    private static ExpCell Cell(string player, int level, int mob, string zone, double average, int kills = 10, ZoneHeat heat = ZoneHeat.Normal) => new("bristle", player, level, mob, zone, heat, kills, average, true);

    [Fact]
    public void The_new_table_compares_zones_only_on_the_same_character_level_and_mob_level()
    {
        var cells = new List<ExpCell>();
        foreach (int mob in new[] { 72, 73, 74 })
        {
            cells.Add(Cell("a", 80, mob, "Test One", mob * 0.01));
            cells.Add(Cell("a", 80, mob, "Test Two", mob * 0.01));
            cells.Add(Cell("a", 80, mob, "Test Rich", mob * 0.01 * 1.25));
            cells.Add(Cell("a", 80, mob, "Test Two", mob * 0.01 * 1.5, heat: ZoneHeat.Hot));
            cells.Add(Cell("b", 80, mob, "Test Split", mob * 0.0004)); // most of this character's experience goes to ability points
        }

        cells.Add(Cell("a", 80, 72, "Test Thin", 0.72)); // one mob level in common
        cells.Add(Cell("a", 80, 72, "Test Few", 0.72, kills: 9)); // not done yet
        cells.Add(Cell("a", 78, 72, "Test Off", 0.72)); // not a level of the checklist
        List<ZemResult> zems = ZemTable.Work(ZemTable.Usable(cells));
        double? Of(string zone, ZoneHeat heat = ZoneHeat.Normal) => zems.Single(z => z.Zone == zone && z.Heat == heat).Value;
        Assert.Equal(1.00, Of("Test One")!.Value, 2);
        Assert.Equal(1.25, Of("Test Rich")!.Value, 2);
        Assert.Equal(1.50, Of("Test Two", ZoneHeat.Hot)!.Value, 2);
        Assert.Null(Of("Test Split"));
        Assert.Null(Of("Test Thin"));
        Assert.DoesNotContain(zems, z => z.Zone is "Test Few" or "Test Off");
    }

    [Fact]
    public void Personas_count_apart_from_51_on_and_names_are_not_sent()
    {
        int day = new DateOnly(2026, 12, 20).DayNumber;
        DayKillRow Row(int level, int d) => new("bristle", "Tester", new DayKill(level, level - 4, "Test Zone", 6, d), 5, 1);
        List<ExpCell> cells = ZemTable.Cells(new[] { Row(50, day), Row(50, day + 1), Row(60, day), Row(60, day + 1), Row(60, day + 2), Row(61, day) }, false,
            (_, _, d) => d == day ? "Bard" : d == day + 1 ? "Cleric" : string.Empty, (_, _, _) => ZoneHeat.Normal, (_, _, _) => false);
        Assert.Equal(10, Assert.Single(cells, c => c.Level == 50).Kills);
        Assert.Equal(3, cells.Count(c => c.Level == 60)); // two personas, and a day it switched on
        Assert.DoesNotContain(cells, c => c.Level == 61);

        using var unzipped = new StreamReader(new System.IO.Compression.GZipStream(new MemoryStream(ZemTable.Pack(cells)), System.IO.Compression.CompressionMode.Decompress));
        string json = unzipped.ReadToEnd();
        Assert.DoesNotContain("Tester", json);
        string rows = JsonDocument.Parse(json).RootElement.GetProperty("rows").GetRawText();
        List<ExpCell> back = ZemTable.Parse($"{{\"installs\":[{rows}]}}");
        Assert.Equal(cells.Select(c => (c.Zone, c.Level, c.MobLevel, c.Kills)), back.Select(c => (c.Zone, c.Level, c.MobLevel, c.Kills)));
        Assert.Equal(4, back.Select(c => c.Player).Distinct().Count());
    }

    private sealed class FakeZem : IZemService
    {
        public string Right = "right";
        public bool HasKey { get; set; }
        public List<IReadOnlyList<ExpCell>> Sent { get; } = new();

        public Task<bool> TakeKeyAsync(string key) => Task.FromResult(HasKey = HasKey || key == Right);

        public Task<bool> UploadAsync(string id, IReadOnlyList<ExpCell> cells)
        {
            Assert.Equal(32, id.Length);
            Sent.Add(cells);
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<ExpCell>> DownloadAsync(string id) => Task.FromResult<IReadOnlyList<ExpCell>>(Array.Empty<ExpCell>());
    }

    private static Harness ZemHarness(Action<AppSettings>? more = null)
    {
        var h = new Harness((s, dir) =>
        {
            s.EqFolderPath = dir;
            Directory.CreateDirectory(Path.Combine(dir, "Resources"));
            File.WriteAllText(Path.Combine(dir, "Resources", "ZoneNames.txt"), "17^Blackburrow^0^0^1^1\n22^East Commonlands^0^0^1^1\n98^The Accursed Temple of Cazic-Thule^0^0^1^1\n113^Kael Drakkel^25^0^3^3\n151^The Bazaar^0^0^4^4\n");
            more?.Invoke(s);
        });
        string store = Path.Combine(h.Dir, "experience.json");
        int day = ExpByLevel.Day(DateTime.UtcNow) - 1;
        var kills = new[] { 9, 10, 11 }.SelectMany(mob => new[] { ("Blackburrow", 1.0), ("East Commonlands", 1.2) }.Select(z =>
            new DayKillEntry { Key = "frostreaver|Stackprime", Level = 15, MobLevel = mob, Zone = z.Item1, Group = 6, Day = day, Kills = 4, Percent = 4 * mob * 0.1 * z.Item2 })).ToList();
        File.WriteAllText(store, JsonSerializer.Serialize(new MobExperienceFile { MercenariesCounted = true, ByZone = true, ByDay = true, Days = kills }));
        h.Pipeline.MobExperience.SetStoragePath(store);
        h.Dialogs.LogFiles = new[] { h.CreateLog("Stackprime") };
        h.Vm.AddLogCommand.Execute(null);
        return h;
    }

    private static async Task OpenZem(Harness h)
    {
        h.Vm.SelectedMainTab = MainViewModel.ProgressTab;
        h.Vm.SelectedProgressTab = MainViewModel.LevelingProgressTab;
        for (int i = 0; i < 3; i++)
        {
            h.Vm.Refresh();
            await h.Vm.ZemTask;
        }
    }

    [Fact]
    public async Task The_checklist_tab_groups_every_zone_and_keeps_its_choices()
    {
        using var h = ZemHarness();
        await OpenZem(h);
        Assert.Equal("frostreaver", h.Vm.SelectedZemServer);
        List<ZemZoneView> zones = h.Vm.ZemGroups.SelectMany(g => g.Zones).ToList();
        Assert.Contains(zones, z => z.Zone == "Blackburrow" && z.IsDone && z.MobLevels == "9, 10, 11");
        Assert.DoesNotContain(zones, z => z.Zone.Contains("Bazaar"));
        Assert.StartsWith("2 of ", h.Vm.ZemProgress);
        Assert.Equal("2 of 2", h.Vm.ZemGroups.Single(g => g.Title == "Level 15").Count);

        h.Vm.ZemGroups.Single(g => g.Title == "Level 15").IsOpen = true;
        h.Vm.SelectedZemShow = MainViewModel.ZemShowOpen;
        Assert.DoesNotContain(h.Vm.ZemGroups.SelectMany(g => g.Zones), z => z.IsDone);
        AppSettings saved = h.Saved();
        Assert.Equal(new[] { "+frostreaver|15" }, saved.ZemGroups);
        Assert.Equal(MainViewModel.ZemShowOpen, saved.ZemShow);
        Assert.False(saved.ZemContribute);
    }

    [Fact]
    public async Task Kills_only_reach_the_new_table_after_contribute_with_the_right_key()
    {
        using var h = ZemHarness();
        var service = new FakeZem { HasKey = false };
        h.Vm.SetZemService(service);
        await OpenZem(h);
        Assert.All(h.Vm.NewZems, z => Assert.False(z.IsKnown || z.Kills > 0));
        Assert.Contains(h.Vm.NewZems, z => z.Zone == "Kael Drakkel");

        await h.Vm.ContributeZemAsync(string.Empty);
        Assert.Equal("Type the admin key first.", h.Vm.ZemContributeText);
        await h.Vm.ContributeZemAsync("wrong");
        Assert.Equal("The admin key was refused.", h.Vm.ZemContributeText);
        Assert.False(h.Vm.IsZemContributing);
        Assert.Empty(service.Sent);

        await h.Vm.ContributeZemAsync("right");
        Assert.True(h.Vm.IsZemContributeGood);
        Assert.Equal(6, Assert.Single(service.Sent).Count);
        await OpenZem(h);
        NewZemView rich = h.Vm.NewZems.Single(z => z.Zone == "East Commonlands"), poor = h.Vm.NewZems.Single(z => z.Zone == "Blackburrow");
        Assert.True(rich.IsKnown && poor.IsKnown);
        Assert.Equal(12, rich.Kills);
        Assert.True(string.CompareOrdinal(rich.Zem, poor.Zem) > 0);
        Assert.True(h.Saved().ZemContribute);

        await h.Vm.ContributeZemAsync(string.Empty); // Stop
        await OpenZem(h);
        Assert.False(h.Vm.IsZemContributing);
        Assert.All(h.Vm.NewZems, z => Assert.Equal(0, z.Kills));
        Assert.Single(service.Sent);
    }

    [Fact]
    public async Task A_saved_admin_key_alone_sends_nothing()
    {
        using var h = ZemHarness();
        var service = new FakeZem { HasKey = true };
        h.Vm.SetZemService(service);
        await OpenZem(h);
        await h.Vm.ZemSyncTask;
        Assert.Empty(service.Sent);
    }
}
