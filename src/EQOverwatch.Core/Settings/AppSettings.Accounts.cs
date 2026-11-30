namespace EQOverwatch.Core.Settings;

// The Accounts tab's settings (EQ Overwatch Advanced). The accounts themselves are kept apart, in the data folder's private folder.
public sealed partial class AppSettings
{
    /// <summary>Seconds from the game's window opening to typing the password.</summary>
    public double AccountLoginWaitSeconds { get; set; } = 15;

    /// <summary>Seconds from the password to entering the server.</summary>
    public double AccountServerWaitSeconds { get; set; } = 10;
}
