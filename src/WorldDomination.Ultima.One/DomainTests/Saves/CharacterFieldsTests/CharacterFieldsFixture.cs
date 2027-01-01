namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterFieldsTests;

internal static class CharacterFieldsFixture
{
    // The bounds as traced in the local Ghidra exports (docs/ultima1/auto-decisions.md, #165), restated here independently of the catalog.
    internal static readonly (string Id, int Offset, int Minimum, int Maximum)[] Traced =
    [
        ("race", 0x10, 0, 3), ("class", 0x12, 0, 3), ("sex", 0x14, 0, 1),
        ("strength", 0x18, 5, 99), ("agility", 0x1a, 10, 99), ("stamina", 0x1c, 10, 99),
        ("charisma", 0x1e, 10, 99), ("wisdom", 0x20, 5, 99), ("intelligence", 0x22, 10, 99),
        ("hitpoints", 0x16, 1, 9999), ("coins", 0x24, 0, 9999), ("food", 0x28, 1, 9999),
        ("gem.0", 0x4c, 0, 99), ("gem.1", 0x4e, 0, 99), ("gem.2", 0x50, 0, 99), ("gem.3", 0x52, 0, 99),
        ("armour.1", 0x56, 0, 255), ("armour.5", 0x5e, 0, 255),
        ("weapon.1", 0x62, 0, 255), ("weapon.15", 0x7e, 0, 255),
        ("spell.1", 0x82, 0, 255), ("spell.10", 0x94, 0, 255),
        ("readied.weapon", 0x2a, 0, 15), ("readied.spell", 0x2c, 0, 10), ("readied.armour", 0x2e, 0, 5)
    ];
}
