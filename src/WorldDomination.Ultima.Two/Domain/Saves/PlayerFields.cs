namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// The fields the launcher may change in the Ultima II <c>PLAYER</c> record (owner answers of 2026-12-24: every field that is a character value, the sixteen items
/// included, and an editable name). Layout and evidence: docs/ultima2/formats.md, "Player record", and docs/ultima2/exe/ULTIMAII-state.md. Counters are packed BCD, so a one-byte count
/// holds 0 to 99 and a two-byte one 0 to 9999. Not offered: the position and map, the era-gate bytes, the rocket, the quest flag, game speed, the scratch bytes and
/// everything the code does not reference. Bytes outside the edited ones are kept exactly.
/// </summary>
public static class PlayerFields
{
    /// <summary>Gets the record offset of the name (12 characters, then NUL).</summary>
    public const int NameOffset = 0;

    private static readonly string[] SexNames = ["Male", "Female"];
    private static readonly string[] RaceNames = ["Human", "Elf", "Dwarf", "Hobbit"];
    private static readonly string[] ClassNames = ["Fighter", "Cleric", "Wizard", "Thief"];
    private static readonly string[] AttributeNames = ["Strength", "Agility", "Stamina", "Charisma", "Wisdom", "Intelligence"];

    // Index 0 is hands, skin and no spell: always available, so it is a choice but never a count.
    private static readonly string[] WeaponNames =
        ["Hands", "Dagger", "Mace", "Axe", "Bow", "Sword", "Great sword", "Light sword", "Phaser", "Quick sword"];

    private static readonly string[] ArmourNames = ["Skin", "Cloth", "Leather", "Chain", "Plate", "Reflect", "Power"];

    private static readonly string[] SpellNames =
        ["None", "Light", "Down ladder", "Up ladder", "Passwall", "Surface", "Prayer", "Magic missile", "Blink", "Kill"];

    private static readonly string[] ItemNames =
    [
        "Ring", "Wand", "Staff", "Boots", "Cloak", "Helm", "Gem", "Ankh", "Red gem", "Skull key", "Green gem", "Brass button", "Blue tassle", "Strange coin", "Green idol",
        "Tri-lithium",
    ];

    private const string BcdByte = "a packed-BCD byte holds 0 to 99; the original adds with ADC/DAA and drops the carry, so it has no lower cap (ULTIMAII-state.md, BCD; 376a)";
    private const string BcdWord = "two packed-BCD bytes hold 0 to 9999; gold and experience are added with ADC/DAA and the carry out of the high byte is dropped (2dc2-2dd3, 2def-2e00, 3732-3740), printed as four digits (51a5)";

    /// <summary>Gets every editable field except the name, in menu order.</summary>
    public static IReadOnlyList<PlayerField> All { get; } = Build();

    /// <summary>Finds a field by <see cref="PlayerField.Id"/>, ignoring case.</summary>
    /// <param name="id">The key.</param>
    /// <returns>The field, or null when there is none.</returns>
    public static PlayerField? Find(string id) =>
        All.FirstOrDefault(field => string.Equals(field.Id, id, StringComparison.OrdinalIgnoreCase));

    private static List<PlayerField> Build()
    {
        var fields = new List<PlayerField>
        {
            new("race", "Race", PlayerFieldGroup.Identity, 0x12, PlayerFieldKind.Byte, 1, 0, 3, "creation offers HUMAN, ELF, DWARF, HOBBIT as 0 to 3 (CharacterGeneration)", RaceNames),
            new("class", "Class", PlayerFieldGroup.Identity, 0x11, PlayerFieldKind.Byte, 1, 0, 3, "creation offers FIGHTER, CLERIC, WIZARD, THIEF as 0 to 3 (CharacterGeneration)", ClassNames),
            new("sex", "Sex", PlayerFieldGroup.Identity, 0x10, PlayerFieldKind.SexLetter, 1, 0, 1, "the record holds the letter M or F (ULTIMAII-state.md, 0x10)", SexNames),
        };
        for (int i = 0; i < AttributeNames.Length; i++)
        {
            fields.Add(new(AttributeNames[i].ToLowerInvariant(), AttributeNames[i], PlayerFieldGroup.Attributes, 0x15 + i, PlayerFieldKind.Bcd, 1, 10, 99,
                "min 10: creation refuses an attribute below 10 (5a66); max 99: " + BcdByte));
        }

        fields.Add(new("hp", "Hit points", PlayerFieldGroup.Supplies, 0x1b, PlayerFieldKind.Bcd, 2, 1, 9999,
            "min 1 (port choice): damage is subtracted from the two bytes and a borrow out of the high byte is death (0bf0-0c00, 0c62), so 0 would die at the next hit; max 9999: " + BcdWord));
        fields.Add(new("experience", "Experience", PlayerFieldGroup.Supplies, 0x20, PlayerFieldKind.Bcd, 2, 0, 9999, "min 0; max 9999: " + BcdWord));
        fields.Add(new("gold", "Gold", PlayerFieldGroup.Supplies, 0x22, PlayerFieldKind.Bcd, 2, 0, 9999, "min 0: a spend above the gold held is refused (2052); max 9999: " + BcdWord));
        fields.Add(new("food", "Food", PlayerFieldGroup.Supplies, 0x1d, PlayerFieldKind.Bcd, 2, 1, 9999,
            "min 1 (port choice): consume_food subtracts from the three bytes and a borrow out of the top one is death (12db-1304), so 0 would die at the next meal; max 9999: " + BcdWord + ". The third byte at 0x1f is the finer pair (12db-12e9) and is kept."));
        fields.Add(new("torches", "Torches", PlayerFieldGroup.Supplies, 0x2e, PlayerFieldKind.Bcd, 1, 0, 99, "min 0; max 99: " + BcdByte));
        fields.Add(new("keys", "Keys", PlayerFieldGroup.Supplies, 0x2f, PlayerFieldKind.Bcd, 1, 0, 99, "min 0; max 99: " + BcdByte));
        fields.Add(new("tools", "Tools", PlayerFieldGroup.Supplies, 0x30, PlayerFieldKind.Bcd, 1, 0, 99, "min 0; max 99: " + BcdByte));

        AddOwned(fields, "weapon", "Weapon: ", WeaponNames, 0x40);
        AddOwned(fields, "armour", "Armour: ", ArmourNames, 0x60);
        AddOwned(fields, "spell", "Spell: ", SpellNames, 0x80);

        fields.Add(new("readied.weapon", "Readied weapon", PlayerFieldGroup.Readied, 0x2b, PlayerFieldKind.Byte, 1, 0, WeaponNames.Length - 1,
            "the game stores a weapon number 0 to 9 (ULTIMAII-state.md, 0x2b); R)eady refuses a weapon whose count is 0 (3ed1), so a non-zero one must be owned and its number times 8 must be below the raw agility byte (3ed4-3ee1)", WeaponNames, PlayerItemKind.Weapon, 0x40));
        fields.Add(new("readied.armour", "Worn armour", PlayerFieldGroup.Readied, 0x2c, PlayerFieldKind.Byte, 1, 0, ArmourNames.Length - 1,
            "the game stores an armour number 0 to 6 (ULTIMAII-state.md, 0x2c); W)ear refuses armour whose count is 0 (4481), so a non-zero one must be owned and its number times 8 must be below the raw strength byte (4484-4491)", ArmourNames, PlayerItemKind.Armour, 0x60));
        fields.Add(new("readied.spell", "Readied spell", PlayerFieldGroup.Readied, 0x2d, PlayerFieldKind.Byte, 1, 0, SpellNames.Length - 1,
            "the game stores a spell number 0 to 9 (ULTIMAII-state.md, 0x2d); M)agic stores any digit 0 to 9 with no check (3ba9-3bac); C)ast tests the charges when casting (3190-319c)", SpellNames, PlayerItemKind.Spell, -1));

        for (int i = 0; i < ItemNames.Length; i++)
        {
            fields.Add(new($"item.{i}", ItemNames[i], PlayerFieldGroup.Items, 0xa0 + i, PlayerFieldKind.Bcd, 1, 0, 99, "min 0; max 99: " + BcdByte));
        }

        return fields;
    }

    // Slot 0 (hands, skin, no spell) is never counted, so a count field exists for slots 1 up.
    private static void AddOwned(List<PlayerField> fields, string prefix, string labelPrefix, string[] names, int firstOffset)
    {
        for (int slot = 1; slot < names.Length; slot++)
        {
            fields.Add(new($"{prefix}.{slot}", labelPrefix + names[slot], PlayerFieldGroup.Owned, firstOffset + slot, PlayerFieldKind.Bcd, 1, 0, 99, "min 0; max 99: " + BcdByte));
        }
    }
}
