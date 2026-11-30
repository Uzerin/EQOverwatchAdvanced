using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EQOverwatch.Core.Accounts;
using EQOverwatch.Core.Backup;
using EQOverwatch.App.Presentation;
using EQOverwatch.Core.Settings;

namespace EQOverwatch.App.ViewModels;

/// <summary>A row of the Accounts tab (the password is never shown).</summary>
public sealed record AccountRow(string Name, string LoginName)
{
    public string Password => "••••••••";
}

// The Accounts tab (EQ Overwatch Advanced): saved logins, and Log In, which starts EverQuest, types the password, enters the last
// played server and stops at character select. One login runs at a time.
public sealed partial class MainViewModel
{
    private readonly AccountStore _accounts = new();
    private bool _accountsLoaded;

    /// <summary>Keeps the passwords (set by the window: Windows data protection for this user).</summary>
    public ISecretProtector? AccountProtector { get; set; }

    /// <summary>Makes what a login drives Windows with (set by the window).</summary>
    public Func<ILoginDriver>? LoginDriverFactory { get; set; }

    /// <summary>The wait between steps of a login (tests skip it).</summary>
    public Func<TimeSpan, CancellationToken, Task>? LoginDelay { get; set; }

    public ObservableCollection<AccountRow> AccountRows { get; } = new();

    [ObservableProperty]
    private string _accountName = string.Empty;

    [ObservableProperty]
    private string _accountLoginName = string.Empty;

    [ObservableProperty]
    private string _accountStatus = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LogInCommand))]
    private bool _isLoggingIn;

    [ObservableProperty]
    private string _accountLoginWaitText = "15";

    [ObservableProperty]
    private string _accountServerWaitText = "10";

    partial void OnAccountLoginWaitTextChanged(string value) => RequestSave();

    partial void OnAccountServerWaitTextChanged(string value) => RequestSave();

    private static double Seconds(string text, double fallback) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out double s) && s is >= 1 and <= 300 ? s : fallback;

    private void RestoreAccounts(AppSettings settings)
    {
        AccountLoginWaitText = Seconds(settings.AccountLoginWaitSeconds.ToString(CultureInfo.CurrentCulture), 15).ToString(CultureInfo.CurrentCulture);
        AccountServerWaitText = Seconds(settings.AccountServerWaitSeconds.ToString(CultureInfo.CurrentCulture), 10).ToString(CultureInfo.CurrentCulture);
    }

    private void SaveAccounts(AppSettings settings)
    {
        settings.AccountLoginWaitSeconds = Seconds(AccountLoginWaitText, 15);
        settings.AccountServerWaitSeconds = Seconds(AccountServerWaitText, 10);
    }

    /// <summary>Reads the saved accounts once (the data folder's private folder).</summary>
    public void LoadAccounts()
    {
        if (!_accountsLoaded && _dataDirectory is not null)
        {
            _accountsLoaded = true;
            _accounts.SetStoragePath(Path.Combine(_dataDirectory, BackupService.PrivateFolder, "accounts.json"));
        }

        ObservableSync.SyncValues(AccountRows, _accounts.All.Select(a => new AccountRow(a.Name, a.LoginName)).ToList());
    }

    /// <summary>Saves the account in the form. An empty password keeps the one saved for that account.</summary>
    public void SaveAccount(string password)
    {
        string name = AccountName.Trim();
        string login = AccountLoginName.Trim();
        if (name.Length == 0 || login.Length == 0)
        {
            AccountStatus = "Give the account a name and a login name.";
            return;
        }

        if (AccountProtector is null)
        {
            AccountStatus = "Passwords can't be kept on this PC.";
            return;
        }

        EqAccount? existing = _accounts.All.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (password.Length == 0 && existing is null)
        {
            AccountStatus = "Type the account's password.";
            return;
        }

        string kept = password.Length > 0 ? AccountProtector.Protect(password) : existing!.ProtectedPassword;
        _accounts.Save(new EqAccount(name, login, kept));
        LoadAccounts();
        AccountName = string.Empty;
        AccountLoginName = string.Empty;
        AccountStatus = $"Saved {name}.";
    }

    [RelayCommand]
    private void EditAccount(AccountRow? row)
    {
        if (row is not null)
        {
            AccountName = row.Name;
            AccountLoginName = row.LoginName;
            AccountStatus = $"Editing {row.Name}: change the login name, or type a new password (leave it empty to keep it), then Save.";
        }
    }

    [RelayCommand]
    private void RemoveAccount(AccountRow? row)
    {
        if (row is null || !_dialogs.Confirm("Remove account", $"Remove {row.Name} and its saved password?"))
        {
            return;
        }

        _accounts.Remove(row.Name);
        LoadAccounts();
        AccountStatus = $"Removed {row.Name}.";
    }

    /// <summary>The running login (for tests).</summary>
    public Task LoginTask { get; private set; } = Task.CompletedTask;

    private bool CanLogIn(AccountRow? row) => !IsLoggingIn;

    [RelayCommand(CanExecute = nameof(CanLogIn))]
    private void LogIn(AccountRow? row)
    {
        if (row is null || IsLoggingIn)
        {
            return;
        }

        LoginTask = LogInAsync(row);
    }

    private async Task LogInAsync(AccountRow row)
    {
        EqAccount? account = _accounts.All.FirstOrDefault(a => a.Name.Equals(row.Name, StringComparison.OrdinalIgnoreCase));
        if (account is null || AccountProtector is null || LoginDriverFactory is null)
        {
            return;
        }

        string? password = AccountProtector.Unprotect(account.ProtectedPassword);
        if (password is null)
        {
            AccountStatus = $"Couldn't read {account.Name}'s saved password. Use Edit and type it again.";
            return;
        }

        IsLoggingIn = true;
        AccountStatus = $"Logging in {account.Name}… leave the EverQuest window in front until it reaches character select.";
        try
        {
            var login = new AccountLogin(LoginDriverFactory(), LoginDelay);
            AccountStatus = await login.LogInAsync(account, password, EqFolderPath ?? string.Empty,
                TimeSpan.FromSeconds(Seconds(AccountLoginWaitText, 15)), TimeSpan.FromSeconds(Seconds(AccountServerWaitText, 10)));
        }
        catch (OperationCanceledException)
        {
            AccountStatus = "Log in stopped.";
        }
        finally
        {
            IsLoggingIn = false;
        }
    }
}
