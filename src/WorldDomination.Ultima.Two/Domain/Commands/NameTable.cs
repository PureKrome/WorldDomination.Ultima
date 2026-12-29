namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The name table at <c>CS:4c60</c>, entries <c>01</c> to <c>4b</c>, which <c>print_table_string</c> (<c>508c</c>) prints by number. The number is a byte: the callers add a base to a record byte with an 8-bit
/// <c>ADC</c>, so a bad record byte often wraps round to another real name, and that name is printed as the original does. A number outside <c>01</c>-<c>4b</c> would print other bytes of the EXE and prints
/// nothing (docs/ultima2/bugs_and_differences.md, row 11).
/// </summary>
internal static class NameTable
{
    public const byte Weapons = 0x13;
    public const byte Armour = 0x1d;
    public const byte Spells = 0x24;
    public const byte Items = 0x2e;
    public const byte Attributes = 0x3e;
    public const byte Races = 0x44;
    public const byte Classes = 0x48;

    // Entry 01 is first: terrain, weapons, armour, spells, items, attributes, races and classes.
    private static readonly string[] Names =
    [
        "IN THE WATER.", "IN A MARSH.", "ON GRASS.", "IN WOODS.", "IN THE MTS.", "NEAR A VILLAGE.", "NEAR A TOWNE.", "NEAR A TOWER.", "NEAR A CASTLE.", "NEAR A DUNGEON.",
        "NEAR A SIGN.", "NEAR A HORSE.", "NEAR A FRIGATE.", "NEAR A PLANE.", "NEAR A ROCKET.", "NEAR ARMOUR.", "NEAR A HOLE.", "ON COBBLE.",
        "HANDS", "DAGGER", "MACE", "AXE", "BOW", "SWORD", "GREAT SWORD", "LIGHT SWORD", "PHASER", "QUICK SWORD",
        "SKIN", "CLOTH", "LEATHER", "CHAIN", "PLATE", "REFLECT", "POWER",
        "NONE", "LIGHT", "DOWN LADDER", "UP LADDER", "PASSWALL", "SURFACE", "PRAYER", "MAGIC MISSILE", "BLINK", "KILL",
        "RING", "WAND", "STAFF", "BOOTS", "CLOAK", "HELM", "GEM", "ANKH", "RED GEM", "SKULL KEY", "GREEN GEM", "BRASS BUTTON", "BLUE TASSLE", "STRANGE COIN", "GREEN IDOL", "TRI-LITHIUM",
        "STRENGTH", "AGILITY", "STAMINA", "CHARISMA", "WISDOM", "INTELL.",
        "HUMAN", "ELF", "DWARF", "HOBBIT",
        "FIGHTER", "CLERIC", "WIZARD", "THIEF",
    ];

    /// <summary>The name printed for <paramref name="value"/> added to <paramref name="first"/>, as a byte.</summary>
    public static string Entry(byte first, int value)
    {
        int number = (byte)(first + value);
        return number >= 1 && number <= Names.Length ? Names[number - 1] : string.Empty;
    }
}
