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

        # Raid
        ## DKP
        ### Guild DKP
        Raid ticks, balances, attendance, items won and history for your whole guild. It works with all sharing turned off and never uses your sharing ID; names, ranks, public notes and DKP are kept on the Overwatch service and only members the guild leader approved can see them.

        ### Setting up a guild
        The guild leader makes a guild dump (in the guild window: Show Offline and Show All Possible on, Hide Alts off, then Dump), picks their own character as the guild leader, sets which ranks may act as officers and raid leaders (any rank names work), and clicks Create Guild. The Settings tab has the invite code and what a tick is worth in each expansion. Ticks, items won and bidding start once another member confirmed the guild leader, the officers and the raid leaders on the DKP tab. Not Right tells everyone that something is wrong; the guild leader can change what each rank may do on the Settings tab. The leader's own alts can't confirm. Old balances can be pasted or opened from a CSV file under Import balances.

        ### Joining
        Type the invite code once, keep the characters you want ticked and click Ask to Join. The guild leader approves you once for all of them. Acting as picks the character whose rank decides what you can do.

        ### Ticks
        Only the guild leader and officers can award ticks. When one of them makes a raid dump in the raid window, it shows up on their DKP tab within a few seconds: click Award, or Skip. Dumps within two minutes count as one. All ticks in an expansion are worth the same. A voice reminder says when the next tick is due. Dumps changed after the game wrote them are not used. While your character is in a raid, a small notice tells you within about five minutes of a new tick whether you were counted. The guild leader can delete a tick made by accident: its DKP and attendance come off again.

        ### Who earns DKP
        On the Members tab the guild leader ticks Earns DKP for each character that earns it; everyone sees the boxes, and each change is in the History. Mains start ticked and alts don't. Only ticked characters in the raid dump get DKP from a tick; the others still count for their player's attendance. A change counts from the next tick, and DKP already earned stays. For a main and one box that each earn their own, turn off Alts share their main's DKP on the Settings tab and tick both. While alts share, a player earns once per tick if any of their ticked characters is there.

        ### Linking alts
        Mark each alt as ALT in the guild window and put your main character's name anywhere in its public note; other text is fine. Then make a new guild dump. The Alts tab shows which of your characters are linked and has a note to copy. The guild leader links the ones whose note names nobody.

        ### Bidding
        A raid leader, officer or the guild leader links the loot in raid chat, one by one or with Link All in the loot window. The items show up over the game and on the Bidding tab, only for them: fix a name, split two items that ran together, remove or add one, and change the copies or the bid time. Approve copies a line with a code; pasted in raid chat it opens the bidding. Every raider in the guild hears "Bidding is open" and gets the bid window over the game (both can be turned off on the Bidding tab).

        Pick the character under Bid as, type your bid and click Bid. You have one bid per item and can change it until the time is up; empty the box and click Change to take it back. Nobody can bid more DKP than they have. If your DKP drops below an open bid, the bid is marked and can't win unless you lower it.

        Nobody sees any bids until the time is up, not even the raid leader. Then the raid leader sees who won and for how much, clicks Award and hands out the item. The winner pays one more than the second highest bid, never more than their own; a sole bidder pays the minimum. Of two copies the two highest bidders each get one and pay one more than the highest bid that lost. Equal bids go to the better attendance in 30 days, then in 90 days, then a random roll. Every member then sees all the bids in the History.

        Before the award the guild leader and officers can click Delete Bid, for example when the winner already has the item. The next highest bidder wins then, and the price is worked out as if that bid was never made. The player gets a notice, and the History shows every member whose bid it was, how much and who deleted it.

        The guild leader sets the usual bid time and the minimum bid of each expansion on the Settings tab.

        ### Items Won
        Raid leaders, officers and the guild leader enter who won what and for how much; it comes off the winner's DKP. An item can never cost more than its winner has. The guild leader can undo an item and change DKP with a reason; corrections and deleted ticks can take a player below 0, shown in red.

        ### History
        Every tick with who was in it, item, all bids on an awarded item, correction, deleted tick, import and change of settings, and who did it. Every member sees the same list from the first day, and nobody can take anything out of it.

        ### Another guild
        DKP belongs to one guild: in a new guild everyone starts at 0. Someone who leaves and comes back to the same guild still has their DKP there.

        ### A new guild leader
        When an officer's guild dump shows that the guild leader left or has another rank, an officer names the new guild leader on the DKP tab, and another member confirms. The new leader must have joined. Until then the old one still leads, and the guild leader or an officer can stop it. The invite code is new afterwards.

        ### Renamed guild ranks
        When a rank was renamed in the game, the next complete guild dump shows it, and the rank keeps what it may do. If it isn't clear, for example with only one or two members, the guild leader is asked whether it is the same rank; until then it acts as Member.

        ### Trying it out
        Tick Test guild before you click Create Guild: a practice copy with made-up raiders that never counts. Use Acting as to try each role, Pretend Leader Change and Pretend a Member Confirms for a new leader, and Delete Guild DKP when you are done.

        # Encounter DPS
        ## Encounter DPS
        ### Reviewing raid boss marks
        Review Marks... in the Raid Bosses window lists every mob players marked as a raid boss, with how many installs marked it, its ranked kills by zone and whether it is locked, blocked or built in. It opens on the marked mobs you haven't locked or blocked yet. Paste the admin key once (it is kept encrypted for your Windows account). Pick a mob, choose All zones or one zone, and click Block: it stops counting as a raid boss for everyone (marks, the ranking, Server First and Raid Link). Unblock undoes it. Lock makes it a raid boss for everyone, without a tick, and nobody can untick it; Unlock undoes it. Locking takes off a block for the same zone and the other way round, and an entry for one zone wins there over one for all zones. This app uses a change at once; other apps read the list within a day.
        """;
}
