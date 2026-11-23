namespace WorldDomination.Ultima.One.Domain.Out;

internal static partial class OutData
{
    /// <summary>The location names at DS:307c, indexed by location (1 to 84; entry 0 is "?").</summary>
    internal static readonly IReadOnlyList<string> LocationNames =
    [
        "?", // DS:2b6c.
        "Britian", // DS:2b6e.
        "Moon", // DS:2b76.
        "Fawn", // DS:2b7b.
        "Paws", // DS:2b80.
        "Montor", // DS:2b85.
        "Yew", // DS:2b8c.
        "Tune", // DS:2b90.
        "Grey", // DS:2b95.
        "Arnold", // DS:2b9a.
        "Linda", // DS:2ba1.
        "Helen", // DS:2ba7.
        "Owen", // DS:2bad.
        "John", // DS:2bb2.
        "Gerry", // DS:2bb7.
        "Wolf", // DS:2bbd.
        "The Snake", // DS:2bc2.
        "Nassau", // DS:2bcc.
        "Clear Lagoon", // DS:2bd3.
        "Stout", // DS:2be0.
        "Gauntlet", // DS:2be6.
        "Imagination", // DS:2bef.
        "Ponder", // DS:2bfb.
        "Wealth", // DS:2c02.
        "Poor", // DS:2c09.
        "Gorlab", // DS:2c0e.
        "Dextron", // DS:2c15.
        "Magic", // DS:2c1d.
        "Wheeler", // DS:2c23.
        "Bulldozer", // DS:2c2b.
        "The Brother", // DS:2c35.
        "Turtle", // DS:2c41.
        "Lost Friends", // DS:2c48.
        "The Castle of Lord British", // DS:2c55.
        "The Castle of the Lost King", // DS:2c70.
        "The Castle Barataria", // DS:2c8c.
        "The Castle Rondorin", // DS:2ca1.
        "The Castle of Olympus", // DS:2cb5.
        "The Black Dragon's Castle", // DS:2ccb.
        "The White Dragon's Castle", // DS:2ce5.
        "The Castle of Shamino", // DS:2cff.
        "The Pillars of Protection", // DS:2d15.
        "The Tower of Knowledge", // DS:2d2f.
        "The Pillars of the Argonauts", // DS:2d46.
        "The Pillar of Ozymandias", // DS:2d63.
        "The Sign Post", // DS:2d7c.
        "The Southern Sign Post", // DS:2d8a.
        "The Eastern Sign Post", // DS:2da1.
        "The Grave of the Lost Soul", // DS:2db7.
        "The Unholy Hole", // DS:2dd2.
        "The Dungeon of Perinia", // DS:2de2.
        "The Dungeon of Montor", // DS:2df9.
        "The Mines of Mt. Drash", // DS:2e0f.
        "Mondain's Gate to Hell", // DS:2e26.
        "The Lost Caverns", // DS:2e3d.
        "The Dungeon of Doubt", // DS:2e4e.
        "The Mines of Mt. Drash II", // DS:2e63.
        "Death's Awakening", // DS:2e7d.
        "The Savage Place", // DS:2e8f.
        "Scorpion Hole", // DS:2ea0.
        "Advari's Hole", // DS:2eae.
        "The Dead Warrior's Fight", // DS:2ebc.
        "The Horror of the Harpies", // DS:2ed5.
        "The Labyrinth", // DS:2eef.
        "Where Hercules Died", // DS:2efd.
        "The Horror of the Harpies II", // DS:2f11.
        "The Gorgon Hole", // DS:2f2e.
        "The Tramp of Doom", // DS:2f3e.
        "The Viper's Pit", // DS:2f50.
        "The Long Death", // DS:2f60.
        "The End...", // DS:2f6f.
        "The Viper's Pit II", // DS:2f7a.
        "The Slow Death", // DS:2f8d.
        "The Guild of Death", // DS:2f9c.
        "The Metal Twister", // DS:2faf.
        "The Troll's Hole", // DS:2fc1.
        "The Skull Smasher", // DS:2fd2.
        "The Spine Breaker", // DS:2fe4.
        "The Dungeon of Doom", // DS:2ff6.
        "The Dead Cat's Life", // DS:300a.
        "The Morbid Adventure", // DS:301e.
        "Free Death Hole", // DS:3033.
        "Dead Man's Walk", // DS:3043.
        "The Dead Cat's Life II", // DS:3053.
        "The Hole to Hades" // DS:306a.
    ];

    /// <summary>The continent suffixes at DS:3174, indexed by continent_of.</summary>
    internal static readonly IReadOnlyList<string> ContinentNames =
    [
        "of Lord British", // DS:3126.
        "of the Feudal Lords", // DS:3136.
        "of the Dark Unknown", // DS:314a.
        "of Danger and Despair" // DS:315e.
    ];

    /// <summary>The overworld monster names at DS:2ab8, indexed by (tile - 19) / 2 (0742).</summary>
    internal static readonly IReadOnlyList<string> OverworldMonsterNames =
    [
        "Ness creature", // DS:2a20.
        "Giant squid", // DS:2a2e.
        "Dragon turtle", // DS:2a3a.
        "Pirate ship", // DS:2a48.
        "Hood", // DS:2a54.
        "Bear", // DS:2a59.
        "Hidden archer", // DS:2a5e.
        "Dark knight", // DS:2a6c.
        "Evil trent", // DS:2a78.
        "Thief", // DS:285a.
        "Orc", // DS:2a83.
        "Knight", // DS:2a87.
        "Necromancer", // DS:2a8e.
        "Evil ranger", // DS:2a9a.
        "Wandering warlock" // DS:2aa6.
    ];

    /// <summary>The dungeon monster names at DS:3930, indexed by monster type.</summary>
    internal static readonly IReadOnlyList<string> DungeonMonsterNames =
    [
        "Ranger", // DS:3860.
        "Skeleton", // DS:3867.
        "Thief", // DS:285a.
        "Giant rat", // DS:3870.
        "Bat", // DS:387a.
        "Spider", // DS:387e.
        "Viper", // DS:3885.
        "Orc", // DS:2a83.
        "Cyclops", // DS:388b.
        "Gelatinous cube", // DS:3893.
        "Ettin", // DS:38a3.
        "Chest", // DS:38a9.
        "Lizard man", // DS:38af.
        "Minatour", // DS:38ba.
        "Carrion creeper", // DS:38c3.
        "Tangler", // DS:38d3.
        "Gremlin", // DS:38db.
        "Wandering eyes", // DS:38e3.
        "Wraith", // DS:38f2.
        "Lich", // DS:38f9.
        "Invisible seeker", // DS:38fe.
        "Mind whipper", // DS:390f.
        "Zorn", // DS:391c.
        "Daemon", // DS:3921.
        "Balron" // DS:3928.
    ];

    /// <summary>The weapon names at DS:277e (Ready menu, Z)tats, the thief).</summary>
    internal static readonly IReadOnlyList<string> WeaponNames =
    [
        "Hands", // DS:26fe.
        "Dagger", // DS:2704.
        "Mace", // DS:270b.
        "Axe", // DS:2710.
        "Rope & Spikes", // DS:2714.
        "Sword", // DS:2722.
        "Great Sword", // DS:2728.
        "Bow & Arrows", // DS:2734.
        "Amulet", // DS:2741.
        "Wand", // DS:2748.
        "Staff", // DS:274d.
        "Triangle", // DS:2753.
        "Pistol", // DS:275c.
        "Light Sword", // DS:2763.
        "Phazor", // DS:276f.
        "Blaster" // DS:2776.
    ];

    /// <summary>The lowercase weapon names at DS:2804 that 10c2 prints.</summary>
    internal static readonly IReadOnlyList<string> ShortWeaponNames =
    [
        "hands", // DS:279e.
        "dagger", // DS:27a4.
        "mace", // DS:27ab.
        "axe", // DS:27b0.
        "rope", // DS:27b4.
        "sword", // DS:27b9.
        "g sword", // DS:27bf.
        "bow", // DS:27c7.
        "amulet", // DS:27cb.
        "wand", // DS:27d2.
        "staff", // DS:27d7.
        "triangle", // DS:27dd.
        "pistol", // DS:27e6.
        "L sword", // DS:27ed.
        "phazor", // DS:27f5.
        "blaster" // DS:27fc.
    ];

    /// <summary>The spell names at DS:2910.</summary>
    internal static readonly IReadOnlyList<string> SpellNames =
    [
        "Prayer", // DS:28b8.
        "Open", // DS:28bf.
        "Unlock", // DS:28c4.
        "Magic Missile", // DS:28cb.
        "Steal", // DS:28d9.
        "Ladder Down", // DS:28df.
        "Ladder Up", // DS:28eb.
        "Blink", // DS:28f5.
        "Create", // DS:28fb.
        "Destroy", // DS:2902.
        "Kill" // DS:290a.
    ];

    /// <summary>The armour names at DS:2968.</summary>
    internal static readonly IReadOnlyList<string> ArmourNames =
    [
        "Skin", // DS:2926.
        "Leather armor", // DS:292b.
        "Chain mail", // DS:2939.
        "Plate mail", // DS:2944.
        "Vacuum suit", // DS:294f.
        "Reflect suit" // DS:295b.
    ];

    /// <summary>The vehicle names at DS:29ae.</summary>
    internal static readonly IReadOnlyList<string> VehicleNames =
    [
        "Foot", // DS:2974.
        "Horse", // DS:2979.
        "Cart", // DS:297f.
        "Raft", // DS:2984.
        "Frigate", // DS:2989.
        "Aircar", // DS:2991.
        "Shuttle", // DS:2998.
        "Time Machine" // DS:29a0.
    ];

    /// <summary>The gem names at DS:29e4.</summary>
    internal static readonly IReadOnlyList<string> GemNames =
    [
        "Red Gem", // DS:29be.
        "Green Gem", // DS:29c6.
        "Blue Gem", // DS:29d0.
        "White Gem" // DS:29d9.
    ];

    /// <summary>The spell incantations at DS:2b56 that 1769 and 13a8 print.</summary>
    internal static readonly IReadOnlyList<string> Incantations =
    [
        "\"POTENTIS-LAUDIS!\"", // DS:2ad6.
        "\"APERTUS!\"", // DS:2ae9.
        "\"PECUNIA!\"", // DS:2af4.
        "\"VASTO!\"", // DS:2aff.
        "\"NUDO!\"", // DS:2b08.
        "\"INFERUS!\"", // DS:2b10.
        "\"ASCENDO!\"", // DS:2b1b.
        "\"DUCIS-EDUCO!\"", // DS:2b26.
        "\"STRUXI!\"", // DS:2b35.
        "\"DELIO!\"", // DS:2b3f.
        "\"INTERFICIO!\"" // DS:2b48.
    ];

    /// <summary>The direction names at DS:37d4 (1 West, 2 East, 3 North, 4 South; 0 is empty).</summary>
    internal static readonly IReadOnlyList<string> DirectionNames =
    [
        "", // DS:37bc.
        "West", // DS:37bd.
        "East", // DS:37c2.
        "North", // DS:37c7.
        "South" // DS:37cd.
    ];

    /// <summary>The blocked_message texts at DS:37ae; index 5 is "Blocked by a".</summary>
    internal static readonly IReadOnlyList<string> BlockedMessages =
    [
        "You can't walk on water!", // DS:3718.
        "Mountains are impassable!", // DS:3731.
        "Aircars can't pass woods!", // DS:374b.
        "Frigates like water!", // DS:3765.
        "Rafts like water!", // DS:377a.
        "Blocked by a", // DS:378c.
        "Can't move on land!" // DS:3799.
    ];

    /// <summary>The attribute names at DS:28aa, indexed by the attribute selector.</summary>
    internal static readonly IReadOnlyList<string> AttributeNames =
    [
        "Hit Points", // DS:2868.
        "Strength", // DS:2873.
        "Agility", // DS:287c.
        "Stamina", // DS:2884.
        "Charisma", // DS:288c.
        "Wisdom", // DS:2895.
        "Intelligence" // DS:289c.
    ];

    /// <summary>The race names at DS:283c.</summary>
    internal static readonly IReadOnlyList<string> RaceNames =
    [
        "Human", // DS:2824.
        "Elf", // DS:282a.
        "Dwarf", // DS:282e.
        "Bobbit" // DS:2834.
    ];

    /// <summary>The class names at DS:2860.</summary>
    internal static readonly IReadOnlyList<string> ClassNames =
    [
        "Fighter", // DS:2844.
        "Cleric", // DS:284c.
        "Wizard", // DS:2853.
        "Thief" // DS:285a.
    ];

    /// <summary>The princess names at DS:31cc, indexed by castle quest - 1.</summary>
    internal static readonly IReadOnlyList<string> PrincessNames =
    [
        "    Julia", // DS:317c.
        "Cassandra", // DS:3186.
        "   Marsha", // DS:3190.
        "    Donna", // DS:319a.
        "  Kristen", // DS:31a4.
        "     Beth", // DS:31ae.
        "     Lori", // DS:31b8.
        "   Dianne" // DS:31c2.
    ];
}
