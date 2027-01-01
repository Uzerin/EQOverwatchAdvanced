namespace EQOverwatch.Core.Settings;

// The ZEM Checklist (EQ Overwatch Advanced).
public sealed partial class AppSettings
{
    /// <summary>Zones left out by hand: "server|level|zone" (and "|hot" for one while it was the hot zone).</summary>
    public List<string>? ZemSkipped { get; set; }

    /// <summary>Groups opened or closed by hand: "+server|80" or "-server|80".</summary>
    public List<string>? ZemGroups { get; set; }

    /// <summary>The Show filter of the checklist.</summary>
    public string? ZemShow { get; set; }

    /// <summary>Your checklist kills go into the new ZEM table: on once the admin key was typed in on the tab, never by itself.</summary>
    public bool ZemContribute { get; set; }

    /// <summary>The random id this install's checklist kills are kept under.</summary>
    public string? ZemId { get; set; }
}
