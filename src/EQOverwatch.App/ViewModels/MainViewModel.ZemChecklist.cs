using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using EQOverwatch.App.Services;
using EQOverwatch.Core.Experience;
using EQOverwatch.Core.History;
using EQOverwatch.Core.Leveling;
using EQOverwatch.Core.Maps;
using EQOverwatch.Core.Parsing;
using EQOverwatch.Core.Settings;
using EQOverwatch.Core.Tlp;

namespace EQOverwatch.App.ViewModels;

/// <summary>A zone on the ZEM Checklist.</summary>
public sealed class ZemZoneView
{
    private readonly Action<bool> _skip;
    private readonly bool _skipped;

    public ZemZoneView(string zone, bool hot, string type, bool done, bool skipped, string kills, string mobLevels, bool aims, string? tip, Action<bool> skip)
    {
        Zone = zone;
        IsHot = hot;
        Type = type;
        IsDone = done;
        _skipped = skipped;
        Kills = kills;
        MobLevels = mobLevels;
        IsAim = aims;
        Tip = tip;
        _skip = skip;
    }

    public string Zone { get; }

    /// <summary>It is the hot zone now.</summary>
    public bool IsHot { get; }

    /// <summary>"Hot zone 80", "Link to 75" or nothing.</summary>
    public string Type { get; }
    public bool IsDone { get; }
    public bool CanSkip => !IsDone;

    /// <summary>"7 / 10".</summary>
    public string Kills { get; }

    /// <summary>The mob levels killed there ("36, 37, 41"), or the ones to go for.</summary>
    public string MobLevels { get; }

    /// <summary>Nothing was killed yet: <see cref="MobLevels"/> says what to go for.</summary>
    public bool IsAim { get; }

    /// <summary>The mobs there near the level, with their levels.</summary>
    public string? Tip { get; }

    /// <summary>All its kills are in, or it was checked off by hand.</summary>
    public bool IsChecked
    {
        get => IsDone || _skipped;
        set => _skip(value);
    }

    public override string ToString() => $"{Zone}|{IsHot}|{Type}|{IsChecked}|{Kills}|{MobLevels}|{Tip}";
}

/// <summary>The zones to do at one character level.</summary>
public sealed partial class ZemGroupView : ObservableObject
{
    private readonly Action<bool> _toggled;

    public ZemGroupView(string title, string count, bool open, IReadOnlyList<ZemZoneView> zones, Action<bool> toggled)
    {
        Title = title;
        Count = count;
        _isOpen = open;
        Zones = zones;
        _toggled = toggled;
    }

    public string Title { get; }

    /// <summary>"3 of 22".</summary>
    public string Count { get; }
    public IReadOnlyList<ZemZoneView> Zones { get; }

    [ObservableProperty]
    private bool _isOpen;

    partial void OnIsOpenChanged(bool value) => _toggled(value);
}

/// <summary>A zone of the new ZEM table.</summary>
public sealed record NewZemView(string Zone, string Zem, string WhileHot, int Kills)
{
    public bool IsKnown => Zem != MainViewModel.ZemUnknown;

    public bool IsHotKnown => WhileHot != "—";
}

// Progress, Leveling, ZEM Checklist (EQ Overwatch Advanced): the kills that are still needed to work out every zone's experience modifier, and
// the table made from them. Only kills of whoever has the admin key go into that table.
public sealed partial class MainViewModel
{
    public const string ZemShowAll = "All zones";
    public const string ZemShowHot = "Hot zones";
    public const string ZemShowOpen = "Not done";
    public const string ZemAllExpansions = "All expansions";

    private static readonly TimeSpan ZemMobsEvery = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan ZemSyncEvery = TimeSpan.FromHours(1);

    private readonly HashSet<string> _zemSkipped = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _zemGroupOpen = new(StringComparer.OrdinalIgnoreCase);
    private IZemService? _zemService;
    private string _zemId = string.Empty;
    private IReadOnlyList<ExpCell> _zemOwn = Array.Empty<ExpCell>();
    private IReadOnlyList<ExpCell> _zemOthers = Array.Empty<ExpCell>();
    private IReadOnlyList<ZemResult> _zemTable = Array.Empty<ZemResult>();
    private DateTime _nextZemRefresh = DateTime.MinValue;
    private DateTime _nextZemSync = DateTime.MinValue;
    private long _zemSent = -1;
    private (long, int, int, int, bool, bool, object?, object?) _zemWorked = (-1, 0, 0, 0, false, false, null, null);
    private bool _zemBusy;
    private bool _zemSyncing;
    private bool _zemShowing;
    private (object? Shared, DateTime At, Dictionary<string, Dictionary<string, (int Lo, int Hi)>> Mobs)? _zemMobs;
    private (string Folder, List<(string Zone, int Expansion)> Zones)? _zemDirectory;
    private string? _zemMain;

    public ObservableCollection<string> ZemServers { get; } = new();

    public IReadOnlyList<string> ZemShowChoices { get; } = new[] { ZemShowAll, ZemShowHot, ZemShowOpen };

    public ObservableCollection<string> ZemExpansions { get; } = new() { ZemAllExpansions };

    [ObservableProperty]
    private string? _selectedZemServer;

    [ObservableProperty]
    private string _selectedZemShow = ZemShowAll;

    [ObservableProperty]
    private string? _selectedZemExpansion = ZemAllExpansions;

    [ObservableProperty]
    private string _zemProgress = string.Empty;

    [ObservableProperty]
    private string _zemHint = string.Empty;

    [ObservableProperty]
    private string _zemEmptyText = string.Empty;

    [ObservableProperty]
    private string _zemAgainText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<ZemGroupView> _zemGroups = Array.Empty<ZemGroupView>();

    [ObservableProperty]
    private IReadOnlyList<NewZemView> _newZems = Array.Empty<NewZemView>();

    /// <summary>Your checklist kills go into the new table.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ZemContributeLabel), nameof(CanTypeZemKey))]
    private bool _isZemContributing;

    /// <summary>What came of contributing.</summary>
    [ObservableProperty]
    private string _zemContributeText = string.Empty;

    [ObservableProperty]
    private bool _isZemContributeGood;

    public string ZemContributeLabel => IsZemContributing ? "Stop" : "Contribute";

    public bool CanTypeZemKey => !IsZemContributing;

    /// <summary>The last time the checklist's numbers were worked out (for tests).</summary>
    public Task ZemTask { get; private set; } = Task.CompletedTask;

    /// <summary>The last exchange with the service (for tests).</summary>
    public Task ZemSyncTask { get; private set; } = Task.CompletedTask;

    public void SetZemService(IZemService service) => _zemService = service;

    partial void OnSelectedZemServerChanged(string? value)
    {
        if (!_zemShowing && value is not null)
        {
            MarkServerPickedByHand("ZemChecklist");
            ShowZemChecklist();
        }
    }

    partial void OnSelectedZemShowChanged(string value)
    {
        if (!_restoring)
        {
            RequestSave();
            ShowZemChecklist();
        }
    }

    partial void OnSelectedZemExpansionChanged(string? value)
    {
        if (!_zemShowing)
        {
            ShowNewZems();
        }
    }

    private void RestoreZemChecklist(AppSettings settings)
    {
        _zemSkipped.Clear();
        _zemSkipped.UnionWith(settings.ZemSkipped ?? new());
        _zemGroupOpen.Clear();
        foreach (string group in (settings.ZemGroups ?? new()).Where(g => g.Length > 1))
        {
            _zemGroupOpen[group[1..]] = group[0] == '+';
        }

        SelectedZemShow = ZemShowChoices.Contains(settings.ZemShow) ? settings.ZemShow! : ZemShowAll;
        _zemId = settings.ZemId ?? string.Empty;
        IsZemContributing = settings.ZemContribute;
        ShowZemContributing(null);
    }

    private void SaveZemChecklist(AppSettings settings)
    {
        settings.ZemSkipped = _zemSkipped.Count == 0 ? null : _zemSkipped.Order(StringComparer.Ordinal).ToList();
        settings.ZemGroups = _zemGroupOpen.Count == 0 ? null : _zemGroupOpen.Select(g => (g.Value ? "+" : "-") + g.Key).Order(StringComparer.Ordinal).ToList();
        settings.ZemShow = SelectedZemShow == ZemShowAll ? null : SelectedZemShow;
        settings.ZemId = _zemId.Length == 0 ? null : _zemId;
        settings.ZemContribute = IsZemContributing;
    }

    /// <summary>
    /// The Contribute button: puts your kills in the new table once the service took the key, and stops when it is on. Without a typed key it
    /// uses the one saved on this PC; that key alone never turns it on.
    /// </summary>
    public async Task ContributeZemAsync(string key)
    {
        if (IsZemContributing)
        {
            IsZemContributing = false;
            _zemOthers = Array.Empty<ExpCell>();
            ShowZemContributing(null);
            RequestSave();
            RefreshZemNow();
            return;
        }

        if (_zemService is not { } service || (key.Trim().Length == 0 && !service.HasKey))
        {
            ShowZemContributing("Type the admin key first.");
            return;
        }

        try
        {
            if (key.Trim().Length > 0 && !await service.TakeKeyAsync(key))
            {
                ShowZemContributing("The admin key was refused.");
                return;
            }
        }
        catch (Exception ex) when (IsZemFailure(ex))
        {
            ShowZemContributing(ex.Message);
            return;
        }

        _zemId = _zemId.Length > 0 ? _zemId : Guid.NewGuid().ToString("N");
        IsZemContributing = true;
        _zemSent = -1;
        ShowZemContributing(null);
        RequestSave();
        ZemSyncTask = SyncZemAsync(DateTime.UtcNow);
        await ZemSyncTask;
        RefreshZemNow();
    }

    private static bool IsZemFailure(Exception ex) => ex is HttpRequestException or TaskCanceledException or InvalidOperationException or FormatException
        or System.Text.Json.JsonException or System.IO.IOException or System.ComponentModel.Win32Exception;

    private void ShowZemContributing(string? problem)
    {
        IsZemContributeGood = IsZemContributing && problem is null;
        ZemContributeText = problem ?? (IsZemContributing ? "✓ Your kills count toward the new table" : string.Empty);
    }

    /// <summary>Sends your checklist kills when there are new ones, and reads those of your other PCs.</summary>
    private async Task SyncZemAsync(DateTime nowUtc)
    {
        if (_zemSyncing || !IsZemContributing || _zemService is not { } service)
        {
            return;
        }

        _zemSyncing = true;
        _nextZemSync = nowUtc + ZemSyncEvery;
        try
        {
            long version = _pipeline.MobExperience.DaysVersion;
            bool there = true;
            if (version != _zemSent)
            {
                Func<List<ExpCell>> work = ZemCellsWork();
                List<ExpCell> cells = await Task.Run(work);
                there = cells.Count == 0 || await service.UploadAsync(_zemId, cells);
                _zemSent = there ? version : -1;
            }

            _zemOthers = await service.DownloadAsync(_zemId);
            ShowZemContributing(there ? null : "Your kills are sent once the service has the new table.");
        }
        catch (Exception ex) when (IsZemFailure(ex))
        {
            ShowZemContributing(ex.Message);
        }
        finally
        {
            _zemSyncing = false;
        }
    }

    private void RefreshZemNow()
    {
        _nextZemRefresh = DateTime.MinValue;
        RefreshZemChecklist();
    }

    /// <summary>Every tick: shares once an hour, and counts new kills while the Leveling tab is open.</summary>
    private void RefreshZemChecklist()
    {
        DateTime now = DateTime.UtcNow;
        if (IsZemContributing && !_zemSyncing && now >= _nextZemSync)
        {
            ZemSyncTask = SyncZemAsync(now);
        }

        if (_zemBusy || SelectedMainTab != ProgressTab || SelectedProgressTab != LevelingProgressTab || now < _nextZemRefresh)
        {
            return;
        }

        _nextZemRefresh = now + TableRefreshEvery;
        _zemShowing = true;
        try
        {
            FillZemServers();
        }
        finally
        {
            _zemShowing = false;
        }

        var state = (_pipeline.MobExperience.DaysVersion, AllHotSightings().Count, GameUpdateDays().Count, ExpByLevel.Day(now), HasAdventurersPerk, IsZemContributing,
            (object?)SharedMobs(), (object?)_zemOthers);
        if (state != _zemWorked)
        {
            ZemTask = WorkOutZemAsync(state);
        }
        else
        {
            ShowZemHint();
        }
    }

    private async Task WorkOutZemAsync((long, int, int, int, bool, bool, object?, object?) state)
    {
        _zemBusy = true;
        try
        {
            Func<List<ExpCell>> work = ZemCellsWork();
            IReadOnlyList<ExpCell> others = _zemOthers;
            bool table = IsZemContributing;
            (_zemOwn, _zemTable) = await Task.Run(() =>
            {
                List<ExpCell> own = work();
                return ((IReadOnlyList<ExpCell>)own, (IReadOnlyList<ZemResult>)(table ? ZemTable.Work(ZemTable.Usable(own.Concat(others))) : new()));
            });
            _zemWorked = state;
        }
        finally
        {
            _zemBusy = false;
        }

        ShowZemChecklist();
        ShowNewZems();
    }

    /// <summary>Gathers what your kills are worked out from (UI thread); the answer does the work on any thread.</summary>
    private Func<List<ExpCell>> ZemCellsWork()
    {
        var days = new HotZoneDays(AllHotSightings(), GameUpdateDays());
        bool perk = HasAdventurersPerk;
        Func<string, string, int, bool> bonus = BonusExpDays();
        return () => ZemTable.Cells(_pipeline.MobExperience.DayKills(), perk, ZemPersona(), days.On, bonus);
    }

    /// <summary>The persona a character played on a (Pacific) day, or empty when it switched that day.</summary>
    private Func<string, string, int, string> ZemPersona()
    {
        var known = new Dictionary<(string, string, int), string>();
        return (character, server, day) =>
        {
            if (!known.TryGetValue((character, server, day), out string? persona))
            {
                persona = _pipeline.Progress.PersonaSwitches(character, server).Any(s => ExpByLevel.Day(s.At) == day) ? string.Empty
                    : _pipeline.Progress.PersonaAt(character, server, DateOnly.FromDayNumber(day).ToDateTime(new TimeOnly(20, 0), DateTimeKind.Utc)) is { Length: > 0 } on ? on : "-";
                known[(character, server, day)] = persona;
            }

            return persona;
        };
    }

    private void FillZemServers()
    {
        List<string> servers = Logs.Select(l => l.ServerName).Where(s => !string.IsNullOrEmpty(s)).Select(s => s.ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal).ToList();
        string? before = SelectedZemServer;
        if (!servers.SequenceEqual(ZemServers))
        {
            ZemServers.Clear();
            servers.ForEach(ZemServers.Add);
        }

        string? server = !IsServerPickedByHand("ZemChecklist") && SelectedLevelingServer is { } played && servers.Contains(played.ToLowerInvariant()) ? played.ToLowerInvariant() : before;
        SelectedZemServer = server is not null && servers.Contains(server) ? server : servers.FirstOrDefault();
        if (SelectedZemServer != before)
        {
            _zemWorked = (-1, 0, 0, 0, false, false, null, null);
        }
    }

    /// <summary>Names the nearest level with zones left, while none of your characters in the game is at one.</summary>
    private void ShowZemHint()
    {
        string hint = string.Empty;
        List<int> open = _zemOpenLevels;
        if (SelectedZemServer is { } server && open.Count > 0
            && !_pipeline.Activity.InGameOn(server, DateTime.UtcNow).Any(c => open.Contains(_pipeline.Roster.GetLevel(c, server)))
            && (_zemMain ?? LevelingCharacter(server)) is { } character && _pipeline.Roster.GetLevel(character, server) is > 0 and int level && !open.Contains(level))
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            int near = open.OrderBy(l => Math.Abs(l - level)).ThenBy(l => l).First();
            hint = $"{character} is level {level.ToString(culture)}. " + (ZemChecklist.IsPriestLevel(near) ? $"Change to {near.ToString(culture)} at the Priest of Discord."
                : $"The nearest level with zones to do is {near.ToString(culture)}.");
        }

        ZemHint = hint;
    }

    private List<int> _zemOpenLevels = new();

    /// <summary>Fills the checklist from the last count (UI thread).</summary>
    public void ShowZemChecklist()
    {
        if (SelectedZemServer is not { } server)
        {
            ZemGroups = Array.Empty<ZemGroupView>();
            ZemProgress = ZemAgainText = ZemHint = string.Empty;
            ZemEmptyText = "Add a log first.";
            return;
        }

        CultureInfo culture = CultureInfo.CurrentCulture;
        int today = ExpByLevel.Day(DateTime.UtcNow);
        var days = new HotZoneDays(AllHotSightings(), GameUpdateDays());
        IReadOnlyList<int> levels = ZemChecklist.Levels(LevelCapOf(server));
        ZemKills kills = ZemChecklist.Count(_zemOwn, server);
        Dictionary<string, Dictionary<string, (int Lo, int Hi)>> mobs = ZemMobs();
        List<ZemEntry> plan = ZemChecklist.Plan(levels, ZemCandidates(server, today, mobs, days), kills);
        _zemMain = _pipeline.MobExperience.DayKills().Where(r => r.Server.Equals(server, StringComparison.OrdinalIgnoreCase)).GroupBy(r => r.Character).MaxBy(g => g.Sum(r => r.Kills))?.Key;
        int busiest = _zemOwn.Where(c => c.Server.Equals(server, StringComparison.OrdinalIgnoreCase) && levels.Contains(c.Level) && !ZemZones.Scales(c.Zone))
            .GroupBy(c => c.Level).OrderByDescending(g => g.Sum(c => c.Kills)).Select(g => g.Key).FirstOrDefault();

        var rows = plan.Select(entry =>
        {
            ZemCount count = entry.Level > 0 ? kills.At(entry.Zone, entry.Heat, entry.Level)
                : kills.Levels(entry.Zone, entry.Heat).Select(l => kills.At(entry.Zone, entry.Heat, l)).MaxBy(c => c.Kills) ?? new ZemCount(0, 0, Array.Empty<int>());
            string id = $"{server}|{entry.Level}|{entry.Zone}{(entry.Heat == ZoneHeat.Hot ? "|hot" : string.Empty)}";
            return (Entry: entry, Count: count, Done: count.Kills >= ZemChecklist.Kills, Id: id, Skipped: _zemSkipped.Contains(id));
        }).ToList();

        var zones = rows.Where(r => r.Entry.LinkTo == 0 && !r.Skipped).ToList();
        ZemProgress = zones.Count == 0 ? string.Empty
            : $"{zones.Count(r => r.Done).ToString("N0", culture)} of {zones.Count.ToString("N0", culture)} {(zones.Count == 1 ? "zone" : "zones")} done";
        List<string> again = rows.Where(r => r is { Done: true, Skipped: false, Entry: { Heat: ZoneHeat.Hot, LinkTo: 0 } }).Select(r => r.Entry.Zone).ToList();
        ZemAgainText = again.Count == 0 ? string.Empty
            : "After the next Game Update: " + (again.Count == 1 ? again[0] : string.Join(", ", again.Take(again.Count - 1)) + " and " + again[^1]) + " again";

        _zemOpenLevels = rows.Where(r => r is { Done: false, Skipped: false, Entry.Level: > 0 }).Select(r => r.Entry.Level).Distinct().Order().ToList();
        int own = _zemMain is { } main ? _pipeline.Roster.GetLevel(main, server) : 0;
        int first = _zemOpenLevels.OrderBy(l => Math.Abs(l - own)).ThenBy(l => l).FirstOrDefault();

        List<ZemGroupView> groups = rows.Where(r => SelectedZemShow == ZemShowHot ? r.Entry.HotLevel > 0 || r.Entry.Heat == ZoneHeat.Hot : SelectedZemShow != ZemShowOpen || r is { Done: false, Skipped: false })
            .GroupBy(r => r.Entry.Level).OrderBy(g => g.Key > 0 ? g.Key : g.Key == ZemChecklist.AnyLevel ? 1000 : 1001).Select(g =>
            {
                string key = $"{server}|{g.Key}";
                var counted = g.Where(r => !r.Skipped).ToList();
                return new ZemGroupView(g.Key > 0 ? $"Level {g.Key.ToString(culture)}" : g.Key == ZemChecklist.AnyLevel ? "Any level (LDoN)" : "Level not known yet",
                    g.Key == ZemChecklist.NoLevel ? counted.Count.ToString(culture) : $"{counted.Count(r => r.Done).ToString(culture)} of {counted.Count.ToString(culture)}",
                    _zemGroupOpen.TryGetValue(key, out bool open) ? open : g.Key == first && first > 0,
                    g.OrderBy(r => r.Skipped).ThenBy(r => r.Done).ThenByDescending(r => r.Entry.Heat == ZoneHeat.Hot).ThenBy(r => ZemZones.Key(r.Entry.Zone), StringComparer.Ordinal)
                        .Select(r => ZemRow(r.Entry, r.Count, r.Done, r.Skipped, r.Id, busiest, mobs, culture)).ToList(),
                    on =>
                    {
                        _zemGroupOpen[key] = on;
                        RequestSave();
                    });
            }).ToList();
        static string Print(IEnumerable<ZemGroupView> all) => string.Join("\n", all.Select(g => $"{g.Title}|{g.Count}|{g.IsOpen}|{string.Join("\n", g.Zones)}"));
        if (Print(groups) != Print(ZemGroups))
        {
            ZemGroups = groups;
        }

        ZemEmptyText = groups.Count > 0 ? string.Empty : rows.Count == 0 ? "No zones known yet: pick your EverQuest folder on Settings." : "Nothing to show here.";
        ShowZemHint();
    }

    private ZemZoneView ZemRow(ZemEntry entry, ZemCount count, bool done, bool skipped, string id, int busiest, Dictionary<string, Dictionary<string, (int Lo, int Hi)>> mobs, CultureInfo culture)
    {
        string Range(int low, int high) => low == high ? low.ToString(culture) : $"{low.ToString(culture)}–{high.ToString(culture)}";
        (int low, int high) = ZemChecklist.AimAt(Math.Max(1, entry.Level));
        bool aims = count.Kills == 0;
        string shown = !aims ? string.Join(", ", count.MobLevels.Select(l => l.ToString(culture))) + (entry.Level == ZemChecklist.AnyLevel ? $" at level {count.Level.ToString(culture)}" : string.Empty)
            : entry.Level == ZemChecklist.NoLevel ? "/con a mob there"
            : entry.Level == ZemChecklist.AnyLevel ? busiest > 0 ? $"Best at level {busiest.ToString(culture)}" : "Any level"
            : entry.Aim.Count == 0 ? $"{(entry.Estimate ? "~ " : string.Empty)}Aim for {Range(low, high)}"
            : "Aim for " + (entry.Aim[^1] - entry.Aim[0] == entry.Aim.Count - 1 ? Range(entry.Aim[0], entry.Aim[^1]) : string.Join(", ", entry.Aim.Select(l => l.ToString(culture))));
        List<string> which = (mobs.GetValueOrDefault(ZemZones.Key(entry.Zone)) ?? new()).Where(m => entry.Level <= 0 || (m.Value.Hi >= low - 2 && m.Value.Lo <= entry.Level + 3))
            .OrderBy(m => m.Value.Lo).ThenBy(m => m.Key, StringComparer.OrdinalIgnoreCase).Select(m => $"{m.Key} ({Range(m.Value.Lo, m.Value.Hi)})").ToList();
        string? tip = entry.Heat == ZoneHeat.Unknown ? "Nobody has seen yet whether this is the hot zone now, so its kills can't count."
            : which.Count > 0 ? string.Join("\n", which.Take(25)) + (which.Count > 25 ? $"\nand {(which.Count - 25).ToString(culture)} more" : string.Empty)
            : entry.Estimate ? "Its level is a rough guess until 3 of its mobs are known." : null;
        return new ZemZoneView(entry.Zone, entry.Heat == ZoneHeat.Hot, entry.LinkTo > 0 ? $"Link to {entry.LinkTo.ToString(culture)}" : entry.HotLevel > 0 ? $"Hot zone {entry.HotLevel.ToString(culture)}" : string.Empty,
            done, skipped, (done ? "✓ " : string.Empty) + $"{Math.Min(count.Kills, ZemChecklist.Kills).ToString(culture)} / {ZemChecklist.Kills.ToString(culture)}", shown, aims, tip, on =>
            {
                _ = on ? _zemSkipped.Add(id) : _zemSkipped.Remove(id);
                RequestSave();
                ShowZemChecklist();
            });
    }

    /// <summary>Every zone with something to fight, and its expansion; a zone the game has twice is on it twice.</summary>
    private List<(string Zone, int Expansion)> ZemDirectory()
    {
        string folder = EqFolderPath ?? string.Empty;
        if (_zemDirectory is not { } known || known.Folder != folder)
        {
            List<(string Zone, int Expansion)> zones = LevelingZones().All.Where(z => z.Expansion > 0 && !ZemZones.IsPeaceful(z.Name))
                .Select(z => (Zone: ZoneVersions.Find(z.Name) is { } twin && twin.Expansion == z.Expansion ? twin.Newer : ZoneNames.Clean(z.Name), z.Expansion))
                .GroupBy(z => ZemZones.Key(z.Zone)).Select(g => g.MinBy(z => z.Expansion)).OrderBy(z => ZemZones.Key(z.Zone), StringComparer.Ordinal).ToList();
            _zemDirectory = known = (folder, zones);
            _zemShowing = true;
            ZemExpansions.Clear();
            ZemExpansions.Add(ZemAllExpansions);
            foreach (int expansion in zones.Select(z => z.Expansion).Distinct().Order())
            {
                ZemExpansions.Add(ZoneDirectory.ExpansionName(expansion));
            }

            SelectedZemExpansion = ZemAllExpansions;
            _zemShowing = false;
        }

        return known.Zones;
    }

    private List<ZemCandidate> ZemCandidates(string server, int today, Dictionary<string, Dictionary<string, (int Lo, int Hi)>> mobs, HotZoneDays days)
    {
        IReadOnlySet<int>? open = TlpServers.Find(server)?.OpenExpansions(DateOnly.FromDayNumber(today));
        return ZemDirectory().Where(z => open is null || open.Contains(z.Expansion)).Select(z =>
        {
            Dictionary<string, (int Lo, int Hi)> here = mobs.GetValueOrDefault(ZemZones.Key(z.Zone)) ?? new();
            return new ZemCandidate(z.Zone, days.On(server, z.Zone, today),
                here.Values.SelectMany(m => Enumerable.Range(m.Lo, m.Hi - m.Lo + 1)).GroupBy(l => l).ToDictionary(g => g.Key, g => g.Count()), here.Count);
        }).ToList();
    }

    /// <summary>The normal mobs of every zone (no named, rare, raid or weak ones), from your /cons and everyone's.</summary>
    private Dictionary<string, Dictionary<string, (int Lo, int Hi)>> ZemMobs()
    {
        DateTime now = DateTime.UtcNow;
        object? shared = SharedMobs();
        if (_zemMobs is { } known && ReferenceEquals(known.Shared, shared) && TableRefreshEvery > TimeSpan.Zero && now - known.At < ZemMobsEvery)
        {
            return known.Mobs;
        }

        const int Widest = 6; // a mob seen over more levels than this is more than one mob
        var found = new Dictionary<string, Dictionary<string, (int Lo, int Hi)>>();
        void Add(string? zone, string mob, int lo, int hi)
        {
            if (zone is not { Length: > 0 } || Core.Firsts.ServerFirstRules.IsNamed(mob) || IsPlayerOrPet(mob))
            {
                return;
            }

            string key = ZemZones.Key(zone);
            if (!found.TryGetValue(key, out var list))
            {
                found[key] = list = new(StringComparer.OrdinalIgnoreCase);
            }

            list[mob] = list.TryGetValue(mob, out var had) ? (Math.Min(had.Lo, lo), Math.Max(had.Hi, hi)) : (lo, hi);
        }

        HashSet<string> killed = KilledMobs();
        foreach (MobLevels l in _mobLevels.All().Where(l => IsSureMob(l.Mob, killed)))
        {
            Add(l.Zone, l.Mob, l.Lowest, l.Highest);
        }

        foreach (SharedLevel l in SharedMobs()?.Levels ?? Array.Empty<SharedLevel>())
        {
            Add(l.Zone, l.Mob, l.Lowest, l.Highest);
        }

        foreach ((string zone, var list) in found)
        {
            foreach ((string mob, (int lo, int hi)) in list.ToList())
            {
                if (hi - lo > Widest || ((_mobLevels.TypeOf(mob, zone)?.Traits ?? MobTraits.None) | (SharedMobs()?.TypeOf(mob, zone) ?? MobTraits.None)) != MobTraits.None)
                {
                    list.Remove(mob);
                }
            }
        }

        _zemMobs = (shared, now, found);
        return found;
    }

    /// <summary>Fills the new table: the zones with a modifier first, then the rest (UI thread).</summary>
    private void ShowNewZems()
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        var results = _zemTable.ToLookup(z => ZemZones.Key(z.Zone));
        var kills = (IsZemContributing ? _zemOwn.Concat(_zemOthers) : Array.Empty<ExpCell>()).GroupBy(c => ZemZones.Key(c.Zone)).ToDictionary(g => g.Key, g => g.Sum(c => c.Kills));
        string? expansion = SelectedZemExpansion is null or ZemAllExpansions ? null : SelectedZemExpansion;
        List<NewZemView> rows = ZemDirectory().Where(z => expansion is null || ZoneDirectory.ExpansionName(z.Expansion) == expansion).Select(z =>
        {
            string key = ZemZones.Key(z.Zone);
            double? Value(ZoneHeat heat) => results[key].FirstOrDefault(r => r.Heat == heat)?.Value;
            return new NewZemView(z.Zone, Value(ZoneHeat.Normal)?.ToString("0.00", culture) ?? ZemUnknown, Value(ZoneHeat.Hot)?.ToString("0.00", culture) ?? "—", kills.GetValueOrDefault(key));
        }).OrderByDescending(z => z.IsKnown || z.IsHotKnown).ToList();
        if (!rows.SequenceEqual(NewZems))
        {
            NewZems = rows;
        }
    }
}
