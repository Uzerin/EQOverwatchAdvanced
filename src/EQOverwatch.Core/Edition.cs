namespace EQOverwatch.Core;

/// <summary>
/// The values that set this build apart from other editions made from the same code (EQ Overwatch keeps its own copy of this file):
/// the name, the repository its updates come from and its settings folder.
/// </summary>
public static class Edition
{
    public const string Name = "EQ Overwatch Advanced";

    /// <summary>The public GitHub repository this edition's releases are published to ("owner/name").</summary>
    public const string Repository = "Uzerin/EQOverwatchAdvanced";

    /// <summary>The installer's id (its Windows uninstall entry) and the installer file's name.</summary>
    public const string InstallId = "EQOverwatchAdvanced";

    /// <summary>Folder under <c>%LocalAppData%</c> that holds this edition's settings and data.</summary>
    public const string SettingsFolderName = "EQOverwatch"; // shared with EQ Overwatch

    /// <summary>Another edition's folder under <c>%LocalAppData%</c> copied on first start when this edition has none yet, or null.</summary>
    public static string? ImportFolderName => null;

    /// <summary>
    /// A folder under <c>%LocalAppData%</c> this edition used before, moved once into <see cref="SettingsFolderName"/> (which is backed up
    /// first), or null.
    /// </summary>
    public static string? MoveFromFolderName => "EQOverwatchAdvanced";

    /// <summary>True: shared data downloads on every open and every hour while the app runs, whether or not a character plays; uploads only follow play.</summary>
    public const bool SyncWithoutPlay = true;
}
