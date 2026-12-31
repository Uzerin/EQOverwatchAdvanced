namespace EQOverwatch.Core.Settings;

// The ZEM Checklist (EQ Overwatch Advanced).
public sealed partial class AppSettings
{
    /// <summary>The kill lists made so far: a list stays the same until the next game update.</summary>
    public List<ZemListSettings>? ZemLists { get; set; }
}

/// <summary>A server and level's list of zones to kill in, made on the game update day <see cref="Since"/> stands for.</summary>
public sealed class ZemListSettings
{
    public string Server { get; set; } = string.Empty;
    public int Level { get; set; }
    public int Since { get; set; }

    /// <summary><see cref="Experience.ZemChecklist.PicksVersion"/> when the zones were picked with everyone's mobs and kills at hand.</summary>
    public int Picks { get; set; }

    public List<ZemZoneSettings> Zones { get; set; } = new();
}

public sealed class ZemZoneSettings
{
    public string Zone { get; set; } = string.Empty;
    public bool Hot { get; set; }

    /// <summary>Killed there again after the next game update.</summary>
    public bool Again { get; set; }

    /// <summary>Checked off by hand.</summary>
    public bool Skipped { get; set; }

    public List<int> MobLevels { get; set; } = new();
}
