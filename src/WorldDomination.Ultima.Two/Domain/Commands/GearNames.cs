namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>The weapon and armour names of the table at <c>CS:4c60</c> that <c>508c</c> prints; the shop lists (<c>TalkTexts</c>) leave out entry 0 and the quick sword.</summary>
internal static class GearNames
{
    /// <summary>Weapons 0-9 (entries <c>n + 0x13</c>): HANDS to QUICK SWORD.</summary>
    public static IReadOnlyList<string> Weapons { get; } =
    [
        "HANDS",
        "DAGGER",
        "MACE",
        "AXE",
        "BOW",
        "SWORD",
        "GREAT SWORD",
        "LIGHT SWORD",
        "PHASER",
        "QUICK SWORD",
    ];

    /// <summary>Armour 0-6 (entries <c>n + 0x1d</c>): SKIN to POWER.</summary>
    public static IReadOnlyList<string> Armour { get; } =
    [
        "SKIN",
        "CLOTH",
        "LEATHER",
        "CHAIN",
        "PLATE",
        "REFLECT",
        "POWER",
    ];
}
