namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>The group a <see cref="CharacterField"/> belongs to, for menus.</summary>
public enum CharacterFieldGroup
{
    /// <summary>Race, class and sex.</summary>
    Identity,

    /// <summary>The six attributes.</summary>
    Attributes,

    /// <summary>Hit points, gold and food.</summary>
    Supplies,

    /// <summary>The counts of the four gems carried.</summary>
    Gems,

    /// <summary>The counts of armour, weapons and spells owned.</summary>
    Owned,

    /// <summary>The readied weapon, armour and spell.</summary>
    Readied
}

/// <summary>What kind of item a readied field points at (0 weapon, 1 armour, 2 spell), so its owned count can be checked.</summary>
public enum CharacterItemKind
{
    /// <summary>Not an item field.</summary>
    None,

    /// <summary>Weapons (record <c>0x60</c>).</summary>
    Weapon,

    /// <summary>Armour (record <c>0x54</c>).</summary>
    Armour,

    /// <summary>Spells (record <c>0x80</c>).</summary>
    Spell
}

/// <summary>
/// One editable field of the 820-byte player record (U1-18, auto-decision #143 option a): a signed 16-bit word at <see cref="Offset"/>
/// that the original EXEs bound. <see cref="Minimum"/> and <see cref="Maximum"/> are the bounds, and <see cref="Source"/> cites the
/// listing address of each one. A field with no traced bound is not in <see cref="CharacterFields"/>.
/// </summary>
/// <param name="Id">The stable key, for example <c>strength</c> or <c>weapon.3</c>.</param>
/// <param name="Label">The label shown to the player (the game's own name where the game has one).</param>
/// <param name="Group">The menu group.</param>
/// <param name="Offset">The record offset of the word (docs/ultima1/formats.md).</param>
/// <param name="Minimum">The lowest value offered.</param>
/// <param name="Maximum">The highest value offered.</param>
/// <param name="Source">The EXE addresses that enforce the bounds.</param>
/// <param name="Choices">The names of the values <see cref="Minimum"/> to <see cref="Maximum"/> for an enumeration, or null for a number.</param>
/// <param name="Item">For an owned count, the item kind; for a readied field, the kind it points at; otherwise none.</param>
/// <param name="ItemIndex">For an owned count, the item's index in its table; otherwise -1.</param>
/// <param name="IsReadied">True for a readied weapon, armour or spell: its index must be one the character owns.</param>
public sealed record CharacterField(
    string Id,
    string Label,
    CharacterFieldGroup Group,
    int Offset,
    int Minimum,
    int Maximum,
    string Source,
    IReadOnlyList<string>? Choices = null,
    CharacterItemKind Item = CharacterItemKind.None,
    int ItemIndex = -1,
    bool IsReadied = false)
{
    /// <summary>Gets the name of <paramref name="value"/> for an enumeration, or its number.</summary>
    /// <param name="value">A value in range.</param>
    /// <returns>The text to show.</returns>
    public string ValueText(int value) =>
        Choices is not null && value >= Minimum && value <= Maximum ? Choices[value - Minimum] : value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
