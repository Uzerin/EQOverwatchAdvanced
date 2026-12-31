namespace EQOverwatch.App.Help;

public static partial class HelpPages
{
    /// <summary>This edition's own help: auto-press, on the Settings, Alerts page next to its Advanced… button.</summary>
    static partial void AddEditionPages(ref string text) => text += """

        # Settings
        ## Alerts
        ### Auto-press on my CH turn
        Advanced… opens the auto-press window. It presses your Complete Heal hotbar key on your turn in a CH chain, only while EverQuest is the window in front; the mouse is never touched. Set the CH key (and an optional assist key), then choose when: on the chat cue with your position tag, or every set number of seconds after your own last Complete Heal. A toggle hotkey turns it on and off from any program, and a red outline shows round the CH Chain overlay while it is on. Check your server's rules on automation before using it.

        # Progress
        ## Leveling
        ### ZEM Checklist
        The kills that are still needed to work out the zones' exp modifiers (the ZEMs on Exp by Level). Pick a server and the level you change to at the Priest of Discord (40, 50, then every 5 up to 85, none above the server's cap); the list opens on the hot zones of the moment, then the zone that links the others best, then zones without a modifier. A zone that isn't hot needs at least 8 kinds of ordinary mobs near the level, or 100 kills by players around it. Each needs 10 kills at the picked level, of mobs of any level. Zones are compared on the mob levels they share, so kill at least 3 mob levels in each that you also killed in another. /con every mob before you kill it: only kills whose level is known count, and not "relatively weak", rare or raid mobs, or kills at the exp cap. Hover over a count to see the mobs near your level. A kill your whole group shares counts once. Tick a zone to leave it out. The list stays the same until the next Game Update, which moves the hot zones; the zones at the bottom are the ones to do again then, as the difference is the hot zone bonus.

        # Encounter DPS
        ## Encounter DPS
        ### Reviewing raid boss marks
        Review Marks... in the Raid Bosses window lists every mob players marked as a raid boss, with how many installs marked it, its ranked kills by zone and whether it is locked, blocked or built in. It opens on the marked mobs you haven't locked or blocked yet. Paste the admin key once (it is kept encrypted for your Windows account). Pick a mob, choose All zones or one zone, and click Block: it stops counting as a raid boss for everyone (marks, the ranking, Server First and Raid Link). Unblock undoes it. Lock makes it a raid boss for everyone, without a tick, and nobody can untick it; Unlock undoes it. Locking takes off a block for the same zone and the other way round, and an entry for one zone wins there over one for all zones. This app uses a change at once; other apps read the list within a day.
        """;
}
