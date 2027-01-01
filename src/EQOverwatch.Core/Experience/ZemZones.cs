namespace EQOverwatch.Core.Experience;

/// <summary>What the ZEM Checklist knows about the zones by itself: the levels their mobs roughly are, and where nothing is fought.</summary>
public static class ZemZones
{
    // The lowest and highest level of the zones, in steps of 5; only used while too few of a zone's mobs are known.
    private static readonly (int Low, int High, string Zones)[] Ranges =
    {
        (1, 10, "Innothule Swamp|Misty Thicket|Qeynos Hills|The Greater Faydark|Toxxulia Forest"),
        (1, 15, "Butcherblock Mountains|East Commonlands|The Steamfont Mountains"),
        (1, 20, "Crescent Reach|Nektulos Forest|North Desert of Ro|The Northern Desert of Ro"),
        (1, 25, "Shadeweaver's Thicket|The Field of Bone|The Swamp of No Hope"),
        (1, 30, "Lake of Ill Omen|The Warsliks Woods"),
        (1, 35, "Temple of Cazic-Thule|The Feerrott|The Qeynos Aqueduct System"),
        (1, 40, "The Commonlands|The Rathe Mountains"),
        (1, 45, "Everfrost Peaks"),
        (1, 60, "Neriak - Third Gate"),
        (1, 75, "Ak'Anon|Cabilis East|Cabilis West|Grobb|Halas|North Freeport|North Kaladim|North Qeynos|Oggok|Rivervale|Shadow Haven|Shadowrest|Shar Vahl|South Kaladim|South Qeynos|Sunset Home|Surefall Glade|The Abysmal Sea|West Freeport"),
        (1, 85, "Erudin|Erudin Palace|Neriak - Commons|Neriak - Foreign Quarter"),
        (1, 95, "East Freeport|Northern Felwithe|Southern Felwithe"),
        (5, 15, "Blackburrow|Erud's Crossing"),
        (5, 20, "Befallen|Clan Crushbone"),
        (5, 25, "Freeport Sewers|Paludal Caverns|South Desert of Ro|The Southern Desert of Ro"),
        (5, 30, "Kurn's Tower|The City of Guk|The Warrens"),
        (5, 35, "The Western Plains of Karana"),
        (5, 40, "The Northern Plains of Karana|The Oasis of Marr|West Commonlands"),
        (5, 50, "The Ocean of Tears"),
        (10, 20, "Dagnor's Cauldron|Highpass Hold"),
        (10, 25, "The Gorge of King Xorbb"),
        (10, 30, "The Temple of Solusek Ro"),
        (10, 35, "The Eastern Plains of Karana|The Estate of Unrest|The Lavastorm Mountains|The Lesser Faydark"),
        (10, 40, "Kithicor Forest"),
        (10, 45, "Hollowshade Moor"),
        (15, 25, "Lake Rathetear"),
        (15, 35, "Nedaria's Landing|Netherbian Lair|The Lair of the Splitpaw|The Southern Plains of Karana"),
        (15, 40, "The Castle of Mistmoore|The Overthere|The Stonebrunt Mountains"),
        (15, 45, "Blightfire Moors|Marus Seru"),
        (15, 50, "Permafrost Keep|Timorous Deep"),
        (20, 30, "High Keep"),
        (20, 35, "Firiona Vie|Najena"),
        (20, 45, "Echo Caverns|Frontier Mountains"),
        (20, 70, "The Forgotten Halls"),
        (25, 35, "The Crypt of Dalnir"),
        (25, 45, "Crystal Caverns|Dawnshroud Peaks|Eastern Wastes|Solusek's Eye|The Iceclad Ocean"),
        (25, 50, "Grimling Forest|The Twilight Sea"),
        (30, 45, "The City of Thurgadin|The Emerald Jungle"),
        (30, 50, "Jaggedpine Forest|Kaesora|Stone Hive|The Great Divide|The Scarlet Desert|Trakanon's Teeth"),
        (30, 55, "Dranik's Scar|The Tower of Frozen Shadow"),
        (30, 60, "Kael Drakkel|Katta Castellum"),
        (35, 50, "Kedge Keep|Mons Letalis|The Burning Woods|The City of Mist|The Dreadlands|The Gulf of Gunthak|The Tenebrous Mountains"),
        (35, 55, "Cobalt Scar|Goru`kar Mesa"),
        (35, 60, "Icewell Keep|Skyshrine"),
        (40, 55, "Dulak's Harbor|Karnor's Castle|Nagafen's Lair|The Fungus Grove|The Grey|The Mines of Nurga|The Wakening Land"),
        (40, 60, "Acrylia Caverns|Chardok|Howling Stones|Natimbi, the Broken Shores|Sanctus Seru|The Broodlands|The Ruins of Sebilis"),
        (40, 65, "The Ruins of Old Paineel|Veksar"),
        (45, 60, "Dragon Necropolis|Grieg's End|The Maiden's Eye|The Plane of Disease|The Plane of Growth|The Plane of Innovation|The Skyfire Mountains|The Temple of Droga|The Torgiran Mines"),
        (45, 65, "Corathus Creep|Lavaspinner's Lair|The Akheva Ruins|The Plane of Fear|The Plane of Hate|The Plane of Justice|The Plane of Nightmare|The Plane of Sky|The Temple of Veeshan|Velketor's Labyrinth"),
        (45, 70, "Dranik's Hollows: Watering Hole"),
        (45, 75, "Academy of Arcane Sciences|Dranik's Hollows|Dranik's Hollows: Fire Pit|Dranik's Hollows: Murkglider Hive|Hall of Truth"),
        (50, 60, "Chardok: The Halls of Betrayal|Ssraeshza Temple|The Deep"),
        (50, 65, "Ruins of Takish-Hiz|Siren's Grotto|The Caverns of Exile|The Crypt of Nadox|The Plane of Mischief|The Umbral Plains|The Western Wastes"),
        (50, 70, "Barren Coast"),
        (50, 75, "Qinimi, Court of Nihilia|The Ruins of Old Guk"),
        (55, 65, "Barindu, Hanging Gardens|Blackfeather Roost|Hate's Fury|The Lair of Terris-Thule|The Plane of Storms|The Plane of Valor|Torment, the Plane of Pain"),
        (55, 70, "Stillmoon Temple|The Undershore|Tirranun's Delve|Torden, the Bastion of Thunder|Vex Thal"),
        (55, 75, "Catacombs of Dranik|Caverns of the Lost|Harbinger's Spire|Katta Castrum|The Bloodfields"),
        (60, 65, "Drunder, the Fortress of Zek|Ruins of Lxanvom|The Halls of Honor"),
        (60, 70, "Riwwi, Coliseum of Games|Sewers of Nihilia, Pool of Sludge|The Temple of Marr"),
        (60, 75, "Arcstone, Isle of Spirits|Ferubi, Forgotten Temple of Taelosia|Kerafyrm's Lair|Nobles' Causeway|Sunderock Springs|Temple of the Korlach|The Ascent|The Sleeper's Tomb|The Steppes|Thundercrest Isles|Veeshan's Peak|Vegarlson, The Earthen Badlands|Wall of Slaughter"),
        (60, 80, "Sewers of Dranik|The Mechamatic Guardian"),
        (65, 70, "Sewers of Nihilia, Emanating Crematory|Sewers of Nihilia, Lair of Trapped Ones|Sewers of Nihilia, Purifying Plant|The Devastation"),
        (65, 75, "Corathus Lair|Doomfire, the Burning Lands|Eryslai, the Kingdom of Wind|Freeport Militia House|Ikkinz, Chambers of Destruction|Inktu'Ta, the Unmasked Chapel|Kod'Taz, Broken Trial Grounds|Monkey Rock|Muramite Proving Grounds|Proving Grounds|Qvic, Prayer Grounds of Calling|Ragrax, Stronghold of the Twelve|Sporali Caverns|Stoneroot Falls|Tacvi, the Broken Temple|The Buried Sea|The Nargilor Pits|The Open Sea|The Plane of Time|The Reef of Coirnav|The Ruined City of Dranik|The Seething Wall|The Tower of Solusek Ro|Tipt, Treacherous Crags|Txevu, Lair of the Elite|Uqua, the Ocean God Chantry|Vxed, the Crumbling Caverns|Yxtta, Pulpit of Exiles"),
        (65, 80, "Jewel of Atiiki|Riftseekers' Sanctum|The Accursed Nest|Theater of Blood"),
        (65, 85, "The Void"),
        (70, 75, "Deadbone Reef|Direwind Cliffs|Icefall Glacier|Illsalin Marketplace|Lair of the Korlach|Maiden's Grave|Relic, the Artifact City|Ruins of Illsalin|Shadowspine|Skylance|Suncrest Isle|Sverag, Stronghold of Rage|Thalassius, the Coral Keep|The Queen's Lair|The Root of Ro|Tunare's Shrine|Valdeholm"),
        (70, 80, "Anguish, the Fallen Palace|Deathknell, Tower of Dissonance|Dragonscale Hills|Dreadspire Keep|Razorthorn, Tower of Sullon Zek|Redfeather Isle|The Elddar Forest|The Hive|Vergalid Mines"),
        (70, 85, "Oceangreen Hills|Oceangreen Village"),
        (70, 90, "Kernagir, the Shining City"),
        (75, 75, "Zhisza, the Shissar Sanctuary"),
        (75, 80, "Blacksail Folly|Bloodmoon Keep|Gyrospire Beza|Gyrospire Zeka|Jardel's Hook|Loping Plains|Silyssar, New Chelsith|Solteris, the Throne of Ro"),
        (75, 85, "Ashengate, Reliquary of the Scale|Blackburrow (Seeds of Destruction)|Bloody Kithicor|Frostcrypt, Throne of the Shade King|Old Commonlands|Temple of Bertoxxulous"),
        (80, 80, "Crypt of Shade|Crystallos, Lair of the Awakened|Deepscar's Den|Fortress Mechanotus|Hills of Shade|Meldrath's Majestic Mansion|S.H.I.P. Workshop|The Steam Factory|Tinmizer's Wunderwerks"),
        (80, 85, "Brell's Arena|Field of Scale|Kaesora Hatchery|Kaesora Library|Kurn's Tower (Seeds of Destruction)|Lair of the Fallen|Toskirakk"),
        (85, 85, "Arthicrex|Brell's Rest|Citadel of the Worldslayer|City of Dranik|Korafax, Home of the Riders|Old Bloodfields|Pellucid Grotto|Precipice of War|Rathe Council Chamber|The Cooling Chamber|The Foundation|The Underquarry"),
        (85, 90, "Brell's Temple|Erudin Burning|Feerrott, the Dream|Fungal Forest|Korascian Warrens|Lichen Creep|The Convorteum|The Grounds|The Library|The Well|Volska's Husk"),
        (85, 95, "Argath, Bastion of Illdaera"),
        (90, 95, "Al'Kabor's Nightmare|Fear Itself|House of Thule|House of Thule, Upper Floors|Miragul's Nightmare|Miragul's Phylactery|Morell's Castle|Sanctum Somnium|Sarith, City of Tides|Valley of Lunanyn"),
        (95, 95, "Beasts' Domain|Erillion, City of Bronze|Pillars of Alra|Rubak Oseka, Temple of the Sea|The Resplendent Temple|Windsong Sanctuary"),
        (95, 100, "East Wastes: Zeixshi-Kar's Awakening|Kael Drakkel: The King's Madness|Sepulcher East|Sepulcher West|Sepulcher of Order|Shard's Landing|The Crystal Caverns: Fragment of Fear"),
        (95, 105, "Chardok (Empires of Kunark)|Ethernere Tainted West Karana|Frontier Mountains (Empires of Kunark)|Gates of Kor-Sha|Kor-Sha Laboratory|Lceanium|The Scorched Woods|The Temple of Droga (Empires of Kunark)"),
        (95, 110, "Howling Stones (Ring of Scale)|Sathir's Tomb|The Overthere (Ring of Scale)|The Skyfire Mountains (Ring of Scale)|Veeshan's Peak (Ring of Scale)"),
        (95, 115, "Chamber of Tears|Crystal Caverns (Torment of Velious)"),
        (100, 100, "Chapterhouse of the Fallen|Chelsith Reborn|Evantil's Abode|Evantil, the Vile Oak|Grelleth's Palace, the Chateau of Filth|Heart of Fear: The Epicenter|Heart of Fear: The Rebirth|Heart of Fear: The Threshold|Plane of Shadow|The Breeding Grounds|The Plane of War|Valley of King Xorbb"),
        (100, 105, "Argin-Hiz|Bixie Warfront|Brother Island|Caverns of Endless Song|Katta Castrum: Deluge|Neriak - Fourth Gate|Sul Vius: Demiplane of Life|Tempest Temple|The Dead Hills|The Plane of Health|Tower of Rot"),
        (100, 110, "Crypt of Sul|Empyr: Realms of Ash|Esianti: Palace of the Winds"),
        (100, 115, "The Reinforced Ruins of Sebilis"),
        (100, 120, "The Sleeper's Tomb (Claws of Veeshan)"),
        (105, 105, "Arx Mentis|Combine Dredge|Degmar, the Lost Castle|Ruins of Lxanvom (The Broken Mirror)|Thuliasaur Island"),
        (105, 110, "Aalishai: Palace of Embers|Gnome Memorial Mountain|Gorowyn|Mearatas: The Stone Demesne|Plane of Smoke|Stratos: Zephyr's Flight|Sul Vius: Demiplane of Decay"),
        (105, 120, "Dragon Necropolis (Claws of Veeshan)"),
        (110, 115, "Eastern Wastes (Torment of Velious)|Skyshrine (Claws of Veeshan)|The Great Divide (Torment of Velious)|The Ry`Gorr Mines|The Tower of Frozen Shadow (Torment of Velious)|Velketor's Labyrinth (Torment of Velious)"),
        (110, 120, "Cobalt Scar (Claws of Veeshan)|Kael Drakkel (Torment of Velious)|The Temple of Veeshan (Claws of Veeshan)|The Western Wastes (Claws of Veeshan)"),
        (110, 130, "Serendyl, Plane of Luck"),
        (115, 120, "Basilica of Adumbration|Bloodfalls|Darklight Caverns|Deepshade|Firefall Pass|Ka Vethan|Paludal Depths|Ruins of Shadow Haven|Shadeweaver's Tangle|Shadow Valley|Shar Vahl, Divided|The Maiden's Eye (Terror of Luclin)|The Umbral Plains (Terror of Luclin)|Vex Thal (Terror of Luclin)"),
        (115, 125, "Hodstock Hills"),
        (120, 125, "Ankexfen Keep|Aureate Covert|Laurion Inn|Moors of Nokk|Pal'Lomen|The Chambers of Puissance|The Gilded Spire|The Harbinger's Cradle|The Hero's Forge|The Theater of Eternity|Timorous Falls|Unkempt Woods"),
    };

    private const string Nothing = "The Arena|Anniversary|April Fools|Aureate Chalet One Room|Aureate Chalet Three Room|Autumn|Brew Day|CODE PH solo|Coterie Chambers|Frostfell|Grand Guild Hall|Guild Hall|Guild Lobby|Hermit's Hideaway Interior|Modest Guild Hall|One Bedroom House Interior|One Room House Interior|Palatial Guild Hall|Shadowed Mount|Spring|Stomples Day|Sunrise Hills|Tempest Festival|The Bazaar|The Gifty Giver|The Guild Lobby|The Nexus|The Plane of Knowledge|The Plane of Tranquility|Three Bedroom House Interior|Three Room House Interior|Wedding Chapel|Winter";

    private static readonly string[] Scaling = { "Deepest Guk:", "Miragul's Menagerie:", "Mistmoore's Catacombs:", "The Rujarkian Hills:", "Takish-Hiz:" };

    private static readonly Dictionary<string, (int Low, int High)> Levels = Ranges.SelectMany(r => r.Zones.Split('|').Select(z => (Zone: z, r.Low, r.High)))
        .ToDictionary(r => Key(r.Zone), r => (r.Low, r.High));

    private static readonly HashSet<string> Peaceful = Nothing.Split('|').Select(Key).ToHashSet();

    /// <summary>A zone's name for comparing: without a leading "The", in lower case.</summary>
    public static string Key(string zone) => (zone.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? zone[4..] : zone).ToLowerInvariant();

    /// <summary>The levels of a zone's mobs as far as they are known without /cons, or null.</summary>
    public static (int Low, int High)? RangeOf(string zone) => Levels.TryGetValue(Key(zone), out var range) ? range : null;

    /// <summary>A Lost Dungeons of Norrath zone: its mobs follow the level of the players who asked for the adventure.</summary>
    public static bool Scales(string zone) => Scaling.Any(s => zone.StartsWith(s, StringComparison.OrdinalIgnoreCase));

    /// <summary>Nothing is fought there: houses, guild halls, holiday copies and the peaceful zones.</summary>
    public static bool IsPeaceful(string zone) => Peaceful.Contains(Key(zone)) || Maps.ZoneNames.IsNonCombat(zone);
}
