using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using EQOverwatch.App.Services;
using EQOverwatch.App.ViewModels;
using EQOverwatch.Core;

namespace EQOverwatch.App;

/// <summary>One row of the review: a marked, blocked or locked mob.</summary>
public sealed record RaidBossReviewRow(string Mob, int Installs, int Kills, string Zones, string Status, bool Everywhere, bool Blocked, AdminMark Mark);

/// <summary>
/// EQ Overwatch Advanced: every mob players marked as a raid boss, with how many installs marked it, its ranked kills by zone and its
/// blocks and locks; block a mob, or lock it as a raid boss, in every zone or in one. A change is used by this app at once; other apps read it within a day.
/// </summary>
public partial class RaidBossReviewWindow : Window
{
    private const string AllZones = "All zones";
    private static readonly HttpClient Http = MakeHttp();
    private readonly MainViewModel _viewModel;
    private readonly RaidBossAdmin _admin = new(Http);
    private List<AdminMark> _marks = new();

    public RaidBossReviewWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        Interop.DarkWindowChrome.Apply(this);
        _viewModel = viewModel;
        ShowKey();
        Loaded += async (_, _) => await LoadAsync();
    }

    private static HttpClient MakeHttp()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"{AppInfo.SettingsFolderName}/{AppInfo.Version.TrimStart('v')}");
        return http;
    }

    private void ShowKey()
    {
        KeyStatus.Text = RaidBossAdmin.HasKey ? "Admin key saved." : "No admin key: read-only until you paste it.";
        ForgetKeyButton.IsEnabled = RaidBossAdmin.HasKey;
        BlockButton.IsEnabled = UnblockButton.IsEnabled = LockButton.IsEnabled = UnlockButton.IsEnabled = RaidBossAdmin.HasKey && Grid.SelectedItem is not null;
    }

    private async void SaveKey_Click(object sender, RoutedEventArgs e)
    {
        if (KeyBox.Password.Trim().Length == 0)
        {
            return;
        }

        RaidBossAdmin.SaveKey(KeyBox.Password);
        KeyBox.Clear();
        ShowKey();
        await LoadAsync();
    }

    private void ForgetKey_Click(object sender, RoutedEventArgs e)
    {
        RaidBossAdmin.ForgetKey();
        _marks.Clear();
        ShowRows();
        ShowKey();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        if (!RaidBossAdmin.HasKey)
        {
            Status.Text = "The review list needs the admin key.";
            return;
        }

        Status.Text = "Reading the marks...";
        try
        {
            _marks = await _admin.MarksAsync();
            _viewModel.SetRaidBossBlocks(RaidBossAdmin.BlockList(_marks));
            ShowRows();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            Status.Text = ex.Message;
        }
    }

    private void Filter_Changed(object sender, EventArgs e)
    {
        if (IsLoaded)
        {
            ShowRows();
        }
    }

    private void ShowRows()
    {
        int show = ShowPicker.SelectedIndex;
        string find = FindBox.Text.Trim();
        string? keep = (Grid.SelectedItem as RaidBossReviewRow)?.Mob;
        var rows = new List<RaidBossReviewRow>();
        foreach (AdminMark m in _marks)
        {
            List<AdminBlock> blocks = m.Blocks ?? new List<AdminBlock>();
            List<AdminMarkZone> zones = m.Zones ?? new List<AdminMarkZone>();
            bool everywhere = blocks.Any(b => string.IsNullOrEmpty(b.Zone));
            bool blocked = blocks.Count > 0;
            List<AdminBlock> locks = m.Locks ?? new List<AdminBlock>();
            bool builtIn = !everywhere && locks.Count == 0 && _viewModel.AlwaysRaidBoss(m.Mob);
            if ((show == 0 && (everywhere || m.Installs == 0 || builtIn || locks.Any(l => string.IsNullOrEmpty(l.Zone))))
                || (show == 1 && locks.Count == 0) || (show == 2 && !blocked))
            {
                continue;
            }

            string zoneText = string.Join(", ", zones.OrderByDescending(z => z.Kills).Select(z => $"{(z.Zone.Length > 0 ? z.Zone : "unknown")} ({z.Kills})"));
            if (find.Length > 0 && !m.Mob.Contains(find, StringComparison.OrdinalIgnoreCase) && !zoneText.Contains(find, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var states = new List<string>();
            if (locks.Count > 0)
            {
                states.Add(Where("Locked", locks));
            }

            if (blocked)
            {
                states.Add(Where("Blocked", blocks));
            }

            string status = states.Count > 0 ? string.Join("; ", states) : builtIn ? "Built in" : "Raid boss";
            rows.Add(new RaidBossReviewRow(m.Mob, m.Installs, zones.Sum(z => z.Kills), zoneText, status, everywhere, blocked, m));
        }

        Grid.ItemsSource = rows;
        Grid.SelectedItem = rows.FirstOrDefault(r => r.Mob == keep);
        int lockedCount = _marks.Count(m => (m.Locks ?? new List<AdminBlock>()).Count > 0);
        int blockedCount = _marks.Count(m => (m.Blocks ?? new List<AdminBlock>()).Count > 0);
        Status.Text = $"{rows.Count} shown. {_marks.Count(m => m.Installs > 0)} mobs marked, {lockedCount} locked, {blockedCount} blocked.";
        ShowPicked();
    }

    /// <summary>"Locked: all zones", "Blocked in Zone One" or both ("Locked: all zones, Zone One").</summary>
    private static string Where(string what, List<AdminBlock> entries)
    {
        string zones = string.Join(", ", entries.Where(e => !string.IsNullOrEmpty(e.Zone)).Select(e => e.Zone));
        return entries.All(e => !string.IsNullOrEmpty(e.Zone)) ? $"{what} in {zones}"
            : $"{what}: all zones" + (zones.Length > 0 ? ", " + zones : string.Empty);
    }

    private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e) => ShowPicked();

    private void ShowPicked()
    {
        ZonePicker.Items.Clear();
        if (Grid.SelectedItem is not RaidBossReviewRow row)
        {
            PickedMob.Text = "Pick a mob.";
            ShowKey();
            return;
        }

        PickedMob.Text = row.Mob;
        ZonePicker.Items.Add(AllZones);
        foreach (string zone in (row.Mark.Zones ?? new List<AdminMarkZone>()).Select(z => z.Zone)
                     .Concat((row.Mark.Blocks ?? new List<AdminBlock>()).Select(b => b.Zone))
                     .Concat((row.Mark.Locks ?? new List<AdminBlock>()).Select(b => b.Zone))
                     .Where(z => !string.IsNullOrEmpty(z)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            ZonePicker.Items.Add(zone);
        }

        ZonePicker.SelectedIndex = 0;
        ShowKey();
    }

    private async void Block_Click(object sender, RoutedEventArgs e) => await SetAsync(locks: false, on: true);

    private async void Unblock_Click(object sender, RoutedEventArgs e) => await SetAsync(locks: false, on: false);

    private async void Lock_Click(object sender, RoutedEventArgs e) => await SetAsync(locks: true, on: true);

    private async void Unlock_Click(object sender, RoutedEventArgs e) => await SetAsync(locks: true, on: false);

    private async Task SetAsync(bool locks, bool on)
    {
        if (Grid.SelectedItem is not RaidBossReviewRow row)
        {
            return;
        }

        string zone = ZonePicker.SelectedItem as string is { } z && z != AllZones ? z : string.Empty;
        string where = zone.Length > 0 ? $" in {zone}" : " in every zone";
        string ask = locks ? $"Lock {row.Mob} as a raid boss{where}? It counts as one for everyone, and nobody can untick it."
            : $"Block {row.Mob}{where}? It stops counting as a raid boss for everyone.";
        if (on && MessageBox.Show(this, ask, Title,
                MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
        {
            return;
        }

        BlockButton.IsEnabled = UnblockButton.IsEnabled = LockButton.IsEnabled = UnlockButton.IsEnabled = false;
        try
        {
            string note = NoteBox.Text.Trim();
            await (locks ? _admin.SetLockedAsync(row.Mob, zone, note, on) : _admin.SetBlockedAsync(row.Mob, zone, note, on));
            NoteBox.Clear();
            await LoadAsync();
            Status.Text = $"{(locks ? on ? "Locked" : "Unlocked" : on ? "Blocked" : "Unblocked")} {row.Mob}{where}. " + Status.Text;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            Status.Text = ex.Message;
        }
        finally
        {
            ShowKey();
        }
    }
}
