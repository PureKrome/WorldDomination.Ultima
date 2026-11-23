namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>The name tables of MONDAIN.EXE, ported with the strings their word pointers reach.</summary>
internal static partial class MondainText
{
    // DS:0x0d72; the strings are reached through a table of word pointers.
    internal static readonly string[] WeaponNames =
    [
        "Hands", "Dagger", "Mace", "Axe",
        "Rope & Spikes", "Sword", "Great Sword", "Bow & Arrows",
        "Amulet", "Wand", "Staff", "Triangle",
        "Pistol", "Light Sword", "Phazor", "Blaster"
    ];

    // DS:0x0df8; the strings are reached through a table of word pointers.
    internal static readonly string[] WeaponShortNames =
    [
        "hands", "dagger", "mace", "axe",
        "rope", "sword", "g sword", "bow",
        "amulet", "wand", "staff", "triangle",
        "pistol", "L sword", "phazor", "blaster"
    ];

    // DS:0x0e30; the strings are reached through a table of word pointers.
    internal static readonly string[] RaceNames =
    [
        "Human", "Elf", "Dwarf", "Bobbit"
    ];

    // DS:0x0e54; the strings are reached through a table of word pointers.
    internal static readonly string[] ClassNames =
    [
        "Fighter", "Cleric", "Wizard", "Thief"
    ];

    // DS:0x0e9e; the strings are reached through a table of word pointers.
    internal static readonly string[] StatNames =
    [
        "Hit Points", "Strength", "Agility", "Stamina",
        "Charisma", "Wisdom", "Intelligence"
    ];

    // DS:0x0f04; the strings are reached through a table of word pointers.
    internal static readonly string[] SpellNames =
    [
        "Prayer", "Open", "Unlock", "Magic Missile",
        "Steal", "Ladder Down", "Ladder Up", "Blink",
        "Create", "Destroy", "Kill"
    ];

    // DS:0x0f5c; the strings are reached through a table of word pointers.
    internal static readonly string[] ArmourNames =
    [
        "Skin", "Leather armor", "Chain mail", "Plate mail",
        "Vacuum suit", "Reflect suit"
    ];

    // DS:0x0fa2; the strings are reached through a table of word pointers.
    internal static readonly string[] VesselNames =
    [
        "Foot", "Horse", "Cart", "Raft",
        "Frigate", "Aircar", "Shuttle", "Time Machine"
    ];

    // DS:0x0fd8; the strings are reached through a table of word pointers.
    internal static readonly string[] GemNames =
    [
        "Red Gem", "Green Gem", "Blue Gem", "White Gem"
    ];

    // DS:0x1dc8; the strings are reached through a table of word pointers.
    internal static readonly string[] DirectionNames =
    [
        "", "West", "East", "North",
        "South"
    ];

    /// <summary>A name from a table, or null if the index is outside it or the DOS string is empty.</summary>
    internal static string? Lookup(string[] table, int index) =>
        index >= 0 && index < table.Length && table[index].Length > 0 ? table[index] : null;
}
