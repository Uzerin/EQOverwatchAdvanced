using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using EQOverwatch.Core.Experience;
using EQOverwatch.Core.History;
using EQOverwatch.Core.Leveling;
using EQOverwatch.Core.Parsing;
using EQOverwatch.Core.Settings;
using EQOverwatch.Core.Tlp;

namespace EQOverwatch.App.ViewModels;

/// <summary>A zone on the ZEM Checklist.</summary>
public sealed class ZemZoneView : ObservableObject
{
    private readonly Action<bool> _skip;
    private readonly bool _skipped;

    public ZemZoneView(string zone, bool hot, bool done, bool skipped, string kills, string mobLevels, string? tip, Action<bool> skip)
    {
        Zone = zone;
        IsHot = hot;
        IsDone = done;
        _skipped = skipped;
        Kills = kills;
        MobLevels = mobLevels;
        Tip = tip;
        _skip = skip;
    }

    public string Zone { get; }
    public bool IsHot { get; }
    public bool IsDone { get; }
    public bool CanSkip => !IsDone;

    /// <summary>"7 / 20".</summary>
    public string Kills { get; }

    /// <summary>The mob levels killed there: "36, 37, 41".</summary>
    public string MobLevels { get; }

    /// <summary>The mobs there that count, with their levels.</summary>
    public string? Tip { get; }

    /// <summary>All its kills are in, or it was checked off by hand.</summary>
    public bool IsChecked
    {
        get => IsDone || _skipped;
        set => _skip(value);
    }
}

// Progress, Leveling, ZEM Checklist (EQ Overwatch Advanced): the kills that are still needed to work out the zones' experience modifiers.
public sealed partial class MainViewModel
{
    private static readonly TimeSpan ZemEvery = TimeSpan.FromSeconds(2);

    private List<ZemListSettings> _zemLists = new();
    private DateTime _nextZemRefresh = DateTime.MinValue;
    private (long, int, string?, int, int, bool, bool) _zemShown;
    private bool _zemShowing;
    private (int Level, DateTime At, Dictionary<string, int> Kills)? _zemKillsNear;
    private (string Server, string? Name) _zemCharacter = (string.Empty, null);

    public ObservableCollection<string> ZemServers { get; } = new();

    public ObservableCollection<int> ZemLevels { get; } = new();

    [ObservableProperty]
    private string? _selectedZemServer;

    [ObservableProperty]
    private int _selectedZemLevel;

    [ObservableProperty]
    private string _zemProgress = string.Empty;

    [ObservableProperty]
    private string _zemHint = string.Empty;

    [ObservableProperty]
    private string _zemEmptyText = string.Empty;

    [ObservableProperty]
    private string _zemAgainText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<ZemZoneView> _zemZones = Array.Empty<ZemZoneView>();

    partial void OnSelectedZemServerChanged(string? value)
    {
        if (!_zemShowing && value is not null)
        {
            MarkServerPickedByHand("ZemChecklist");
            _zemShowing = true;
            FillZemLevels(value, pick: true);
            _zemShowing = false;
            ShowZemChecklist();
        }
    }

    partial void OnSelectedZemLevelChanged(int value)
    {
        if (!_zemShowing && value > 0)
        {
            ShowZemChecklist();
        }
    }

    private void RestoreZemChecklist(AppSettings settings) => _zemLists = settings.ZemLists?.ToList() ?? new();

    private void SaveZemChecklist(AppSettings settings) => settings.ZemLists = _zemLists.Count == 0 ? null : _zemLists.ToList();

    /// <summary>Every tick, while the Leveling tab is open: counts new kills.</summary>
    private void RefreshZemChecklist()
    {
        DateTime now = DateTime.UtcNow;
        if (SelectedMainTab != ProgressTab || SelectedProgressTab != LevelingProgressTab || now < _nextZemRefresh)
        {
            return;
        }

        _nextZemRefresh = now + ZemEvery;
        _zemShowing = true;
        try
        {
            FillZemServers();
        }
        finally
        {
            _zemShowing = false;
        }

        ShowZemHint();
        var state = (_pipeline.MobExperience.DaysVersion, _expWorked.GetHashCode(), SelectedZemServer, SelectedZemLevel, AllHotSightings().Count, SharedMobs() is not null, _pooledLeveling is not null);
        if (state != _zemShown)
        {
            ShowZemChecklist();
            _zemShown = state;
        }
    }

    private void FillZemServers()
    {
        List<string> servers = Logs.Select(l => l.ServerName).Where(s => !string.IsNullOrEmpty(s)).Select(s => s.ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal).ToList();
        if (!servers.SequenceEqual(ZemServers))
        {
            ZemServers.Clear();
            servers.ForEach(ZemServers.Add);
        }

        string? before = SelectedZemServer;
        if (!IsServerPickedByHand("ZemChecklist") && SelectedLevelingServer is { } played && servers.Contains(played.ToLowerInvariant()))
        {
            SelectedZemServer = played.ToLowerInvariant();
        }

        SelectedZemServer = SelectedZemServer is { } s && servers.Contains(s) ? s : servers.FirstOrDefault();
        if (SelectedZemServer is { } server)
        {
            FillZemLevels(server, pick: server != before || SelectedZemLevel == 0);
        }
    }

    /// <summary>Fills the levels the Priest of Discord offers on the server, and picks the one nearest below your own.</summary>
    private void FillZemLevels(string server, bool pick)
    {
        IReadOnlyList<int> levels = ZemChecklist.PriestLevels(LevelCapOf(server));
        int keep = SelectedZemLevel;
        if (!levels.SequenceEqual(ZemLevels))
        {
            ZemLevels.Clear();
            foreach (int level in levels)
            {
                ZemLevels.Add(level);
            }
        }

        int own = LevelingCharacter(server) is { } character ? _pipeline.Roster.GetLevel(character, server) : 0;
        SelectedZemLevel = !pick && levels.Contains(keep) ? keep : levels.LastOrDefault(l => l <= own) is > 0 and int near ? near : own > 0 ? levels[0] : levels[^1];
    }

    /// <summary>Asks for the level change while none of your characters in the game is at the level: names the one whose kills count most here.</summary>
    private void ShowZemHint()
    {
        ZemHint = string.Empty;
        if (SelectedZemServer is not { } server || SelectedZemLevel <= 0
            || _pipeline.Activity.InGameOn(server, DateTime.UtcNow).Any(c => _pipeline.Roster.GetLevel(c, server) == SelectedZemLevel))
        {
            return;
        }

        string? character = _zemCharacter.Server == server ? _zemCharacter.Name : null;
        character ??= LevelingCharacter(server);
        int level = character is null ? 0 : _pipeline.Roster.GetLevel(character, server);
        if (level > 0 && level != SelectedZemLevel)
        {
            ZemHint = $"{character} is level {level.ToString(CultureInfo.CurrentCulture)}. Change to {SelectedZemLevel.ToString(CultureInfo.CurrentCulture)} at the Priest of Discord.";
        }
    }

    /// <summary>Counts the kills and fills the list, making it first when there is none since the last game update (UI thread).</summary>
    public void ShowZemChecklist()
    {
        ShowZemHint();
        if (SelectedZemServer is not { } server || SelectedZemLevel is not (> 0 and int level))
        {
            ZemZones = Array.Empty<ZemZoneView>();
            ZemProgress = ZemAgainText = string.Empty;
            ZemEmptyText = "Add a log first.";
            return;
        }

        if (_expWorked.Item1 < 0 || (!IsExpFresh && !_zemLists.Any(l => l.Server == server && l.Level == level && l.Zones.Count > 0)))
        {
            ZemEmptyText = "Reading your kills…"; // the zones' modifiers decide which zones are on the list
            return;
        }

        CultureInfo culture = CultureInfo.CurrentCulture;
        var days = new HotZoneDays(AllHotSightings(), GameUpdateDays());
        int today = ExpByLevel.Day(DateTime.UtcNow);
        int since = days.Since(DateOnly.FromDayNumber(today)).DayNumber;
        IReadOnlyList<DayKillRow> rows = _pipeline.MobExperience.DayKills();
        _zemCharacter = (server, rows.Where(r => r.Server.Equals(server, StringComparison.OrdinalIgnoreCase)).GroupBy(r => r.Character).MaxBy(g => g.Sum(r => r.Kills))?.Key);
        ShowZemHint();
        var kills = ZemChecklist.Count(rows, server, level, days.On, BonusExpDays());
        (int low, int high) = ZemChecklist.MobLevels(level);
        Dictionary<string, Dictionary<string, (int Lo, int Hi)>> mobs = ZemMobs(low, high);
        ZemListSettings list = ZemListFor(server, level, since, days, today, mobs, kills);

        int done = 0, all = 0;
        ZemZones = list.Zones.Select(z =>
        {
            (int count, IReadOnlyList<int> levels) = ZemChecklist.InZone(kills, z.Zone, z.Hot);
            bool full = count >= ZemChecklist.Kills;
            if (!z.Skipped)
            {
                done += full ? 1 : 0;
                all++;
            }

            List<string> which = (mobs.GetValueOrDefault(z.Zone) ?? new()).OrderBy(m => m.Value.Lo).ThenBy(m => m.Key, StringComparer.OrdinalIgnoreCase)
                .Select(m => $"{m.Key} ({m.Value.Lo.ToString(culture)}{(m.Value.Hi > m.Value.Lo ? "–" + m.Value.Hi.ToString(culture) : string.Empty)})").ToList();
            string? tip = which.Count == 0 ? null : string.Join("\n", which.Take(25)) + (which.Count > 25 ? $"\nand {which.Count - 25} more" : string.Empty);
            string shown = (full ? "✓ " : string.Empty) + $"{Math.Min(count, ZemChecklist.Kills).ToString(culture)} / {ZemChecklist.Kills.ToString(culture)}";
            string killed = levels.Count == 0 ? "—" : string.Join(", ", levels.Select(l => l.ToString(culture)));
            return new ZemZoneView(z.Zone, z.Hot, full, z.Skipped, shown, killed, tip, on =>
            {
                z.Skipped = on;
                RequestSave();
                ShowZemChecklist();
            });
        }).ToList();
        ZemProgress = all == 0 ? string.Empty : $"{done.ToString(culture)} of {all.ToString(culture)} {(all == 1 ? "zone" : "zones")} done";
        List<string> again = list.Zones.Where(z => z is { Again: true, Skipped: false }).Select(z => z.Zone).ToList();
        ZemAgainText = again.Count == 0 ? string.Empty
            : (again.Count == 1 ? again[0] : string.Join(", ", again.Take(again.Count - 1)) + " and " + again[^1]) + " again";
        ZemEmptyText = list.Zones.Count == 0 ? $"No open zone with enough known mobs near level {level.ToString(culture)} yet." : string.Empty;
    }

    /// <summary>The zones' modifiers were worked out with the hot zones known now.</summary>
    private bool IsExpFresh => _expWorked.Item2 == AllHotSightings().Count;

    private ZemListSettings ZemListFor(string server, int level, int since, HotZoneDays days, int today, Dictionary<string, Dictionary<string, (int Lo, int Hi)>> mobs,
        Dictionary<(string Zone, ZoneHeat Heat, int MobLevel), int> kills)
    {
        ZemListSettings? list = _zemLists.FirstOrDefault(l => l.Server == server && l.Level == level);
        IReadOnlySet<int>? open = TlpServers.Find(server)?.OpenExpansions(DateOnly.FromDayNumber(today));
        Core.Maps.ZoneDirectory zones = LevelingZones();
        bool named = zones.All.Any(); // EQ's zone list was found: a name that isn't on it is no zone
        bool IsOpen(string zone) => zones.ByName(zone) is { Count: > 0 } infos ? open is null || infos.Any(z => open.Contains(z.Expansion)) : !named;
        Dictionary<string, int> killsNear = LevelingKillsNear(level);
        List<ZemCandidate> Candidates() => mobs.Where(z => IsOpen(z.Key)).Select(z => new ZemCandidate(z.Key, days.On(server, z.Key, today),
            z.Value.SelectMany(m => Enumerable.Range(m.Value.Lo, m.Value.Hi - m.Value.Lo + 1)).GroupBy(l => l).ToDictionary(g => g.Key, g => g.Count()),
            z.Value.Count, killsNear.GetValueOrDefault(z.Key))).ToList();

        if (!IsExpFresh && list is { Zones.Count: > 0 })
        {
            return list; // the hot zones just loaded or changed: wait for the modifiers that go with them
        }

        // The list stays as it was made until the next game update, or until other hot zones are seen.
        bool loaded = (!UseSharedMobStats || SharedMobs() is not null) && (!UseSharedLeveling || _pooledLeveling is not null);
        if (list is { Zones.Count: > 0 } && list.Since == since && !loaded)
        {
            return list; // everyone's mobs and kills are still on their way
        }

        HashSet<string> begun = (list is not null && list.Since == since ? list.Zones : new()).Where(z => !z.Hot && ZemChecklist.InZone(kills, z.Zone, false).Kills > 0)
            .Select(z => z.Zone).ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<ZemZoneSettings> plan = ZemChecklist.Plan(level, Candidates(), _expFit, kills, begun);
        static IEnumerable<string> Hot(IEnumerable<ZemZoneSettings> zones) => zones.Where(z => z.Hot).Select(z => z.Zone).Order(StringComparer.OrdinalIgnoreCase);
        if (list is { Zones.Count: > 0 } && list.Since == since && list.Picks == ZemChecklist.PicksVersion && Hot(list.Zones).SequenceEqual(Hot(plan), StringComparer.OrdinalIgnoreCase))
        {
            return list;
        }

        foreach (ZemZoneSettings zone in plan)
        {
            zone.Skipped = list is not null && list.Since == since && list.Zones.Any(z => z.Skipped && z.Hot == zone.Hot && z.Zone.Equals(zone.Zone, StringComparison.OrdinalIgnoreCase));
        }

        if (list is null)
        {
            _zemLists.Add(list = new ZemListSettings { Server = server, Level = level });
        }

        list.Since = since;
        list.Picks = loaded ? ZemChecklist.PicksVersion : 0;
        list.Zones = plan;
        if (plan.Count > 0)
        {
            RequestSave();
        }

        return list;
    }

    /// <summary>Everyone's kills per zone in the level bands around a level.</summary>
    private Dictionary<string, int> LevelingKillsNear(int level)
    {
        if (_zemKillsNear is { } known && known.Level == level && known.At == _pooledLevelingAt)
        {
            return known.Kills;
        }

        int band = LevelingRanking.BandOf(level), next = LevelingRanking.BandOf(level + 1);
        Dictionary<string, int> kills = PooledLevelingRows().Where(r => r.Band == band || r.Band == next).GroupBy(r => r.Zone, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Kills), StringComparer.OrdinalIgnoreCase);
        _zemKillsNear = (level, _pooledLevelingAt, kills);
        return kills;
    }

    /// <summary>The normal mobs of every zone near a level (no named, rare, raid or weak ones), from your /cons and everyone's.</summary>
    private Dictionary<string, Dictionary<string, (int Lo, int Hi)>> ZemMobs(int low, int high)
    {
        const int Widest = 6; // a mob seen over more levels than this is more than one mob
        var found = new Dictionary<string, Dictionary<string, (int Lo, int Hi)>>(StringComparer.OrdinalIgnoreCase);
        void Add(string? zone, string mob, int lo, int hi)
        {
            if (zone is not { Length: > 0 } || Core.Firsts.ServerFirstRules.IsNamed(mob) || IsPlayerOrPet(mob))
            {
                return;
            }

            if (!found.TryGetValue(zone, out var list))
            {
                found[zone] = list = new(StringComparer.OrdinalIgnoreCase);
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

        foreach ((string zone, var list) in found.ToList())
        {
            foreach ((string mob, (int lo, int hi)) in list.ToList())
            {
                if (hi < low || lo > high || hi - lo > Widest
                    || ((_mobLevels.TypeOf(mob, zone)?.Traits ?? MobTraits.None) | (SharedMobs()?.TypeOf(mob, zone) ?? MobTraits.None)) != MobTraits.None)
                {
                    list.Remove(mob);
                }
            }

            if (list.Count == 0)
            {
                found.Remove(zone);
            }
        }

        return found;
    }
}
