namespace EQOverwatch.App.Help;

public static partial class HelpPages
{
    /// <summary>This edition's own help: auto-press, on the Settings, Alerts page next to its Advanced… button.</summary>
    static partial void AddEditionPages(ref string text) => text += """

        # Settings
        ## Alerts
        ### Auto-press on my CH turn
        Advanced… opens the auto-press window. It presses your Complete Heal hotbar key on your turn in a CH chain, only while EverQuest is the window in front; the mouse is never touched. Set the CH key (and an optional assist key), then choose when: on the chat cue with your position tag, or every set number of seconds after your own last Complete Heal. A toggle hotkey turns it on and off from any program, and a red outline shows round the CH Chain overlay while it is on. Check your server's rules on automation before using it.

        # Encounter DPS
        ## Encounter DPS
        ### Reviewing raid boss marks
        Review Marks... in the Raid Bosses window lists every mob players marked as a raid boss, with how many installs marked it, its ranked kills by zone and whether it is locked, blocked or built in. It opens on the marked mobs you haven't locked or blocked yet. Paste the admin key once (it is kept encrypted for your Windows account). Pick a mob, choose All zones or one zone, and click Block: it stops counting as a raid boss for everyone (marks, the ranking, Server First and Raid Link). Unblock undoes it. Lock makes it a raid boss for everyone, without a tick, and nobody can untick it; Unlock undoes it. Locking takes off a block for the same zone and the other way round, and an entry for one zone wins there over one for all zones. This app uses a change at once; other apps read the list within a day.
        """;
}
