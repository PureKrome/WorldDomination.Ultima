namespace WorldDomination.Ultima.One.Domain.Gen;

/// <summary>
/// GEN.EXE text ported verbatim into source (decision U1-16). The comment on each value is its offset in the
/// initialized data segment (DS), as traced in docs/ultima1/exe/GEN.EXE.md.
/// </summary>
internal static class GenData
{
    // Main menu (06bb).
    public const string MenuTitle1 = "*** Ultima I ***"; // DS:01b2
    public const string MenuTitle2 = "from darkest"; // DS:01c3
    public const string MenuTitle3 = "dungeons, to"; // DS:01d0
    public const string MenuTitle4 = "deepest space!"; // DS:01dd
    public const string MenuGenerate = "a) Generate new character"; // DS:01ec
    public const string MenuContinue = "b) Continue previous game"; // DS:0206
    public const string MenuPrompt = "Thy choice: "; // DS:0220

    // Race, sex and class selection (07e2, 0995, 0a91).
    public const string RacePrompt = "Select thy race: "; // DS:022d
    public static readonly string[] RaceChoices = ["a) Human", "b) Elf", "c) Dwarf", "d) Bobbit"]; // DS:023f, 0248, 024f, 0258
    public const string RaceLabel = "Race: "; // DS:0262
    public const string SexPrompt = "Select thy sex: "; // DS:0269
    public static readonly string[] SexChoices = ["a) Male", "b) Female"]; // DS:027a, 0282
    public const string SexLabel = "Sex: "; // DS:028c
    public static readonly string[] SexNames = ["Male", "Female"]; // DS:0292, 0297
    public const string ClassPrompt = "Select thy class: "; // DS:029e
    public static readonly string[] ClassChoices = ["a) Fighter", "b) Cleric", "c) Wizard", "d) Thief"]; // DS:02b1, 02bc, 02c6, 02d0
    public const string ClassLabel = "Class: "; // DS:02d9
    public const string NamePrompt = "Enter thy name: "; // DS:02e1
    public const string CreationHeading = " Character Generation "; // DS:02f2
    public const string SavePrompt = "Save this character? (Y-N) "; // DS:0309
    public const string SaveEcho = "Yes"; // DS:0325, printed by 0d50 after Y at the end of the prompt

    // Race and class names reached through the DS:013c and DS:0160 pointer tables (strings at DS:0124..0134, 0144..015a).
    public static readonly string[] RaceNames = ["Human", "Elf", "Dwarf", "Bobbit"];
    public static readonly string[] ClassNames = ["Fighter", "Cleric", "Wizard", "Thief"];

    // Attribute allocation (0ef6). The attribute lines are the DOS text up to, not including, the two value digits.
    public const string PointsLeft = "Points left to distribute:"; // DS:032b

    /// <summary>Attribute names with dot leaders, DS:0346, 0359, 036c, 037f, 0392 and 03a5 (value digits dropped).</summary>
    public static readonly string[] Attributes =
    [
        "Strength........",
        "Agility.........",
        "Stamina.........",
        "Charisma........",
        "Wisdom..........",
        "Intelligence...."
    ];

    public static readonly string[] AllocationHelp = // DS:03b8, 03dd, 03fe, 0421, 0444
    [
        "Move cursor with up and down arrows;",
        "increase and decrease attributes",
        "with left and right arrows.  Press",
        "space bar when finished, or escape",
        "to return to the main menu."
    ];

    // Save error (136f).
    public const string SaveError = "Error writing out character"; // DS:0463
    public const string ReturnPrompt = "Press RETURN"; // DS:047f

    // Roster and replacement (1455, 14bb).
    public const string RosterSeparator = ") "; // DS:048f
    public const string ReplacementHeading = " Character Replacement "; // DS:0492

    public static readonly string[] ReplacementHelp = // DS:04aa, 04c8, 04e8, 0503, 0521
    [
        "The roster is full.  Type the",
        "number of the character to wish",
        "to replace with a new one.",
        "Press ESCAPE to return to the",
        "main menu..."
    ];

    // OUT hand-off and character selection (16dc).
    public static readonly string[] Loading = ["Please wait whilst", "thy game loads"]; // DS:0579, 058c
    public const string SelectionHeading = " Character Selection "; // DS:059b

    public static readonly string[] NoCharacters = // DS:05b1, 05d2, 05f4, 0616
    [
        "There are no Ultima I characters",
        "saved on this disk.  Press RETURN",
        "to generate a character or ESCAPE",
        "to return to the main menu..."
    ];

    public static readonly string[] SelectionHelp = // DS:0634, 0656, 0678
    [
        "Type number of character you wish",
        "to use in Ultima I.  Press ESCAPE",
        "to go to the main menu..."
    ];
}
