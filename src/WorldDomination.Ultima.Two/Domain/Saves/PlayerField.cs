namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>The group a <see cref="PlayerField"/> belongs to, for menus.</summary>
public enum PlayerFieldGroup
{
    /// <summary>Race, class and sex.</summary>
    Identity,

    /// <summary>The six attributes.</summary>
    Attributes,

    /// <summary>Hit points, experience, gold, food, torches, keys and tools.</summary>
    Supplies,

    /// <summary>The counts of weapons, armour and spells owned.</summary>
    Owned,

    /// <summary>The readied weapon, worn armour and readied spell.</summary>
    Readied,

    /// <summary>The sixteen special items.</summary>
    Items,
}

/// <summary>How a <see cref="PlayerField"/> is stored in the record.</summary>
public enum PlayerFieldKind
{
    /// <summary>Packed BCD: <see cref="PlayerField.Bytes"/> bytes, high digits first.</summary>
    Bcd,

    /// <summary>One plain binary byte (race, class and the readied indices).</summary>
    Byte,

    /// <summary>One ASCII letter: <c>M</c> (value 0) or <c>F</c> (value 1).</summary>
    SexLetter,
}

/// <summary>What a readied field points at, so its owned count can be checked.</summary>
public enum PlayerItemKind
{
    /// <summary>Not a readied field.</summary>
    None,

    /// <summary>Weapons (owned counts from <c>0x41</c>).</summary>
    Weapon,

    /// <summary>Armour (owned counts from <c>0x61</c>).</summary>
    Armour,

    /// <summary>Spells (charges from <c>0x81</c>).</summary>
    Spell,
}

/// <summary>
/// One editable field of the Ultima II <c>PLAYER</c> record, as the launcher's "Edit character" window offers it. <see cref="Minimum"/> and <see cref="Maximum"/> are
/// the bounds in decimal (a BCD field is shown and chosen as the number its digits spell); <see cref="Source"/> says where the bound comes from.
/// </summary>
/// <param name="Id">The stable key, for example <c>strength</c> or <c>weapon.3</c>.</param>
/// <param name="Label">The label shown to the player (the game's own name where it has one).</param>
/// <param name="Group">The menu group.</param>
/// <param name="Offset">The record offset of the first byte.</param>
/// <param name="Kind">How the value is stored.</param>
/// <param name="Bytes">How many bytes the value uses (2 for the two shown bytes of gold, hit points, experience and food; otherwise 1).</param>
/// <param name="Minimum">The lowest value offered.</param>
/// <param name="Maximum">The highest value offered.</param>
/// <param name="Source">The evidence for the bounds.</param>
/// <param name="Choices">The names of the values <see cref="Minimum"/> to <see cref="Maximum"/> for an enumeration, or null for a number.</param>
/// <param name="Readied">For a readied field, the kind of item it points at; otherwise none. A weapon or armour index other than 0 must be owned (the game checks when it is readied).</param>
/// <param name="OwnedOffset">For a readied weapon or armour, the record offset of owned count 0 of its kind; -1 when the game does not require ownership (a spell) or the field is not readied.</param>
public sealed record PlayerField(
    string Id,
    string Label,
    PlayerFieldGroup Group,
    int Offset,
    PlayerFieldKind Kind,
    int Bytes,
    int Minimum,
    int Maximum,
    string Source,
    IReadOnlyList<string>? Choices = null,
    PlayerItemKind Readied = PlayerItemKind.None,
    int OwnedOffset = -1)
{
    /// <summary>Gets the name of <paramref name="value"/> for an enumeration, or its number.</summary>
    /// <param name="value">A value in range.</param>
    /// <returns>The text to show.</returns>
    public string ValueText(int value) =>
        Choices is not null && value >= Minimum && value <= Maximum ? Choices[value - Minimum] : value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
