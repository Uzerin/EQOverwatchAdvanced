using EQOverwatch.Core.Dkp;

namespace EQOverwatch.Core.Settings;

// Guild DKP.
public sealed partial class AppSettings
{
    /// <summary>The guilds whose DKP this PC joined, each with its own random key (never the sharing ids).</summary>
    public List<DkpGuildSetting>? DkpGuilds { get; set; }

    /// <summary>The guild shown on the DKP tab.</summary>
    public string? DkpGuild { get; set; }

    /// <summary>Raid dumps already awarded or skipped.</summary>
    public List<string>? DkpDoneDumps { get; set; }
}
