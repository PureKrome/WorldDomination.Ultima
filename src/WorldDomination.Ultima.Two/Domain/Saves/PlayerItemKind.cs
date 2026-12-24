namespace WorldDomination.Ultima.Two.Domain.Saves;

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
