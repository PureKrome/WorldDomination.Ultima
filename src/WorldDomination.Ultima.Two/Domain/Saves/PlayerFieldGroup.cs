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
