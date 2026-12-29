namespace WorldDomination.Ultima.One.Domain.Gen;

/// <summary>
/// One line of the character creation info (enhancement 4, #175): a plain statement and where it comes from. Nothing is listed without a traced
/// formula, so every line carries the listing address that proves it, the port member that holds the rule and the document that describes it.
/// </summary>
/// <param name="Text">The statement. Host-only wording (D3 in bugs_and_differences.md); the numbers and formulas are the game's.</param>
/// <param name="Address">The <c>listing.asm</c> address, such as <c>OUT 1000:0c9a</c> (several are separated by commas).</param>
/// <param name="Code">The member of this port that implements the rule.</param>
/// <param name="Doc">The document and section that describe it.</param>
public sealed record CreationExplanation(string Text, string Address, string Code, string Doc);

/// <summary>
/// What the choices in GEN's character creation do, tied to the traced formulas (#175). The race and class stat bonuses are GEN's own
/// (<c>07e2</c>, <c>0a91</c>) and are what <see cref="GenCreation"/> applies; the effects in play are only those whose formula is ported and documented
/// (OUT, MONDAIN). A stat, race, class or sex with nothing traced shows nothing for that part.
/// </summary>
public static class CreationInfo
{
    /// <summary>The number of attributes: Strength, Agility, Stamina, Charisma, Wisdom, Intelligence.</summary>
    public const int AttributeCount = 6;

    private const string GenDoc = "docs/ultima1/exe/GEN.EXE.md#creation-and-replacement";
    private const string OutDoc = "docs/ultima1/exe/OUT.EXE.md";
    private const string DungeonDoc = "docs/ultima1/exe/OUT-dungeons.md";
    private const string MondainDoc = "docs/ultima1/exe/MONDAIN.EXE.md#player-stat-words-used-in-combat";

    // Race, DOS A-D order: Human Int +5 (08e0), Elf Agi +5 (08fa), Dwarf Str +5 (0914), Bobbit Wis +10 (092e) and Str -5 (0933).
    private static readonly int[][] RaceBonuses =
    [
        [0, 0, 0, 0, 0, 5],
        [0, 5, 0, 0, 0, 0],
        [5, 0, 0, 0, 0, 0],
        [-5, 0, 0, 0, 10, 0]
    ];

    // Class, DOS A-D order: Fighter Str +10 (0b77) and Agi +10 (0b7c), Cleric Wis +10 (0b9f), Wizard Int +10 (0bb9), Thief Agi +10 (0bd3).
    private static readonly int[][] ClassBonuses =
    [
        [10, 10, 0, 0, 0, 0],
        [0, 0, 0, 0, 10, 0],
        [0, 0, 0, 0, 0, 10],
        [0, 10, 0, 0, 0, 0]
    ];

    private static readonly string[] RaceAddresses = ["GEN 1000:08e0", "GEN 1000:08fa", "GEN 1000:0914", "GEN 1000:092e, 1000:0933"];
    private static readonly string[] ClassAddresses = ["GEN 1000:0b77, 1000:0b7c", "GEN 1000:0b9f", "GEN 1000:0bb9", "GEN 1000:0bd3"];

    private static readonly CreationExplanation[][] StatEffects =
    [
        [
            new("Hit damage is a random number from 2 up to Strength + 8 x the readied weapon number (outdoors and in dungeons).",
                "OUT 1000:0c9a, 1000:1015", "DungeonRun.Attack, OutSurvival.RollWeaponDamage", DungeonDoc)
        ],
        [
            new("Chance to hit a monster is Agility + 50 out of 100 (outdoors and in dungeons).",
                "OUT 1000:0c8c, 1000:1006", "DungeonRun.Attack, OutSurvival.RollWeaponDamage", DungeonDoc),
            new("A dungeon chest trap goes off when your Agility is below the roll of 1 to 75; a Thief is never trapped.",
                "OUT 1000:7bb1, 1000:7bb7", "DungeonRun.Unlock", DungeonDoc)
        ],
        [
            new("A dungeon monster hits you when a roll of 1 to 255 is above Stamina / 2 + 8 x the readied armour number + 56.",
                "OUT 1000:880f", "DungeonRun.MonsterAttack", DungeonDoc),
            new("An outdoor monster attack that reaches you hits when a roll of 1 to 255 is below 200 - Stamina / 2 - 8 x the readied armour number.",
                "OUT 1000:8328", "OutSurvival.AttackPlayer", OutDoc),
            new("In a tavern, a courtesan can approach once the drinks you have bought exceed Stamina / 4.",
                "OUT 1000:62f5", "OutTavern.AfterDrink", OutDoc)
        ],
        [
            new("Selling armour pays Charisma / 4 coins x the armour number.",
                "OUT 1000:680c", "OutShops.EquipmentPrice", OutDoc),
            new("Selling a weapon pays (Charisma + 40) x n x n / 256 + 1 coins, n being the weapon number.",
                "OUT 1000:63d4", "OutShops.EquipmentPrice", OutDoc)
        ],
        [
            new("Outdoors, Magic Missile and Kill succeed when a roll of 1 to 100 is below Wisdom + 50 (a Cleric always succeeds).",
                "OUT 1000:199b, 1000:1980", "OutSession.FinishCast", OutDoc),
            new("A spell costs (200 - Wisdom) / 32 x the spell number to buy.",
                "OUT 1000:6bac", "OutShops.EquipmentPrice", OutDoc)
        ],
        [
            new("Food costs 5 - Intelligence / 20 coins per lot of ten.",
                "OUT 1000:6e2d", "OutShops.FoodPrice", OutDoc),
            new("Buying armour costs (200 - Intelligence) / 4 x the armour number.",
                "OUT 1000:67f1", "OutShops.EquipmentPrice", OutDoc),
            new("Buying a weapon costs (255 - Intelligence) x n x n / 256 + 5, n being the weapon number.",
                "OUT 1000:63b3", "OutShops.EquipmentPrice", OutDoc),
            new("Buying a vehicle costs (200 - Intelligence) / 5 x n x n, n being the vehicle number.",
                "OUT 1000:7034", "OutShops.TransportPrice", OutDoc),
            new("Magic Missile damage is a random number from 1 up to Intelligence, before the readied weapon's multiplier.",
                "OUT 1000:12f2", "DungeonRun.MagicMissile, DungeonRun.MissileDamage", DungeonDoc),
            new("In the last battle a spell works when a roll of 1 to 249 is below Intelligence + 160 (a Cleric always succeeds), and Magic Missile damage is 2 up to Intelligence.",
                "MONDAIN 1000:062b, 1000:0a80", "MondainSession.SpellWorks", MondainDoc)
        ]
    ];

    private static readonly CreationExplanation[][] RaceEffects =
    [
        [new("Human: Intelligence +5.", RaceAddresses[0], "GenCreation.PressKey", GenDoc)],
        [new("Elf: Agility +5.", RaceAddresses[1], "GenCreation.PressKey", GenDoc)],
        [new("Dwarf: Strength +5.", RaceAddresses[2], "GenCreation.PressKey", GenDoc)],
        [new("Bobbit: Wisdom +10 and Strength -5.", RaceAddresses[3], "GenCreation.PressKey", GenDoc)]
    ];

    private static readonly CreationExplanation[][] ClassEffects =
    [
        [new("Fighter: Strength +10 and Agility +10.", ClassAddresses[0], "GenCreation.PressKey", GenDoc)],
        [
            new("Cleric: Wisdom +10.", ClassAddresses[1], "GenCreation.PressKey", GenDoc),
            new("A Cleric's outdoor Magic Missile and Kill casts always succeed.", "OUT 1000:1980", "OutSession.FinishCast", OutDoc),
            new("A Cleric's spells in the last battle always work.", "MONDAIN 1000:0637", "MondainSession.SpellWorks", MondainDoc)
        ],
        [
            new("Wizard: Intelligence +10.", ClassAddresses[2], "GenCreation.PressKey", GenDoc),
            new("A Wizard can be sold spell numbers 1 to 10; other classes 1 to 6.", "OUT 1000:6cb4", "OutShops.EquipmentStock", OutDoc)
        ],
        [
            new("Thief: Agility +10.", ClassAddresses[3], "GenCreation.PressKey", GenDoc),
            new("A Thief is never caught in a dungeon chest trap.", "OUT 1000:7bb7", "DungeonRun.Unlock", DungeonDoc),
            new("Stealing in a castle is caught about 15% of the time for a Thief, 30% for other classes.", "OUT 1000:5bbc, 1000:5bd0", "InteriorVisit.Caught", OutDoc)
        ]
    ];

    private static readonly CreationExplanation[][] SexEffects =
    [
        [
            new("Male: no stat change. Sex is used only for words: a tavern tip (\"wench\"), the Z)tats label and the castle shout (\"Wench!\").", "GEN 1000:0a2b, OUT 1000:5f9a, 1000:c093, 1000:2ca2", "GenCreation.PressKey, OutTavern, InteriorVisit", GenDoc)
        ],
        [
            new("Female: no stat change. Sex is used only for words: a tavern tip (\"lecher\"), the Z)tats label and the castle shout (\"Lecher!\").", "GEN 1000:0a37, OUT 1000:5f9a, 1000:c093, 1000:2ca2", "GenCreation.PressKey, OutTavern, InteriorVisit", GenDoc)
        ]
    ];

    /// <summary>The name of an attribute as GEN prints it, without the dot leaders (DS:0346 and the five after it).</summary>
    /// <param name="attribute">The attribute index in GEN order.</param>
    /// <returns>The name.</returns>
    public static string AttributeName(int attribute) => GenData.Attributes[attribute].TrimEnd('.');

    /// <summary>The choice line GEN lists for a race (<c>a) Human</c>, DS:023f and the three after it).</summary>
    /// <param name="race">The race index in DOS A-D order.</param>
    /// <returns>The line.</returns>
    public static string RaceChoice(int race) => GenData.RaceChoices[race];

    /// <summary>The choice line GEN lists for a class (<c>a) Fighter</c>, DS:02b1 and the three after it).</summary>
    /// <param name="characterClass">The class index in DOS A-D order.</param>
    /// <returns>The line.</returns>
    public static string ClassChoice(int characterClass) => GenData.ClassChoices[characterClass];

    /// <summary>The number of sexes, races and classes GEN offers.</summary>
    public const int SexCount = 2, RaceCount = 4, ClassCount = 4;

    /// <summary>The in-play effects of an attribute (0 Strength to 5 Intelligence), each traced; empty for an unknown index.</summary>
    /// <param name="attribute">The attribute index in GEN order.</param>
    /// <returns>The explanations.</returns>
    public static IReadOnlyList<CreationExplanation> ForAttribute(int attribute) =>
        (uint)attribute < StatEffects.Length ? StatEffects[attribute] : [];

    /// <summary>What a race (0 Human to 3 Bobbit) changes: the GEN bonus, which is all the game ties to a race. Empty for an unknown index.</summary>
    /// <param name="race">The race index in DOS A-D order.</param>
    /// <returns>The explanations.</returns>
    public static IReadOnlyList<CreationExplanation> ForRace(int race) => (uint)race < RaceEffects.Length ? RaceEffects[race] : [];

    /// <summary>What a class (0 Fighter to 3 Thief) changes: the GEN bonus and the effects traced in OUT and MONDAIN. Empty for an unknown index.</summary>
    /// <param name="characterClass">The class index in DOS A-D order.</param>
    /// <returns>The explanations.</returns>
    public static IReadOnlyList<CreationExplanation> ForClass(int characterClass) =>
        (uint)characterClass < ClassEffects.Length ? ClassEffects[characterClass] : [];

    /// <summary>What a sex (0 male, 1 female) changes. Empty for an unknown index.</summary>
    /// <param name="sex">The sex index in DOS A-B order.</param>
    /// <returns>The explanations.</returns>
    public static IReadOnlyList<CreationExplanation> ForSex(int sex) => (uint)sex < SexEffects.Length ? SexEffects[sex] : [];

    /// <summary>The attribute bonus of a race, in attribute order (GEN <c>07e2</c>).</summary>
    /// <param name="race">The race index in DOS A-D order.</param>
    /// <returns>Six signed amounts.</returns>
    public static ReadOnlySpan<int> RaceBonus(int race) => RaceBonuses[race];

    /// <summary>The attribute bonus of a class, in attribute order (GEN <c>0a91</c>).</summary>
    /// <param name="characterClass">The class index in DOS A-D order.</param>
    /// <returns>Six signed amounts.</returns>
    public static ReadOnlySpan<int> ClassBonus(int characterClass) => ClassBonuses[characterClass];

    /// <summary>
    /// The attributes after a race and/or class bonus: GEN adds the bonus straight to the allocated value with no cap (the cap of 25 applies only
    /// while allocating), so this is a plain sum. Race and class bonuses add in either order.
    /// </summary>
    /// <param name="attributes">The six attributes now.</param>
    /// <param name="race">The race to add, or null for none.</param>
    /// <param name="characterClass">The class to add, or null for none.</param>
    /// <returns>The six attributes that result.</returns>
    public static int[] Resulting(ReadOnlySpan<int> attributes, int? race, int? characterClass)
    {
        int[] result = attributes.ToArray();
        for (int i = 0; i < result.Length && i < AttributeCount; i++)
        {
            result[i] += (race is { } r ? RaceBonuses[r][i] : 0) + (characterClass is { } c ? ClassBonuses[c][i] : 0);
        }

        return result;
    }
}
