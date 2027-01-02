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
        The kills that are still needed to work out every zone's exp modifier (ZEM). Pick a server: every zone with something to fight that its expansions have opened is listed under the character level to kill it at, every 5 levels up to the server's cap (not 45, which the Priest of Discord doesn't offer). Click a level to open or close it; Show lists all zones, the ones that can be hot zones, or the ones not done. Each zone needs 10 kills at exactly that level. Any mob level counts, but 3 should be the same as in other zones of the group, as zones are compared on the mob levels they share; Mob Levels says what to aim for, a few levels below you, as those give less exp and so leave room for more kills. "~" marks a zone whose level is a rough guess until 3 of its mobs were /con'd. /con every mob before you kill it: only kills whose level is known count, and not "relatively weak", rare or raid mobs, kills at the exp cap or on bonus exp days. Link zones are on the list at two levels, so those levels can be compared. Lost Dungeons of Norrath zones follow your level: do them at any one level of the list, best the one where you have the most kills. Zones under "Level not known yet" need a /con there first. Tick a zone to leave it out. A zone done while it is the hot zone comes back after the next Game Update, as it needs 10 kills when it isn't hot too.

        ### New ZEMs
        The ZEMs worked out from checklist kills only; the table on Exp by Level stays as it is, from everyone's kills. Paste the admin key next to the checklist and click Contribute: your checklist kills, older ones too, then go into the new table, now and once an hour when there are new ones. The key is kept encrypted for your Windows account, and the service checks it every time; without it nothing you kill reaches the table, and it stays empty. A key saved for Review Marks doesn't turn this on by itself: click Contribute with the box empty to use it. Stop turns it off; what was sent stays. Character names are not sent. A zone gets a ZEM once it has 10 kills at a level and 3 mob levels in common with other zones, killed by the same character at the same level (and the same persona from level 51 on). 1.00 is the middle zone. While Hot is its modifier as the hot zone.

        # Encounter DPS
        ## Encounter DPS
        ### Reviewing raid boss marks
        Review Marks... in the Raid Bosses window lists every mob players marked as a raid boss, with how many installs marked it, its ranked kills by zone and whether it is locked, blocked or built in. It opens on the marked mobs you haven't locked or blocked yet. Paste the admin key once (it is kept encrypted for your Windows account). Pick a mob, choose All zones or one zone, and click Block: it stops counting as a raid boss for everyone (marks, the ranking, Server First and Raid Link). Unblock undoes it. Lock makes it a raid boss for everyone, without a tick, and nobody can untick it; Unlock undoes it. Locking takes off a block for the same zone and the other way round, and an entry for one zone wins there over one for all zones. This app uses a change at once; other apps read the list within a day.
        """;
}
