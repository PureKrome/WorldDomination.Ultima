namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>File offsets (<c>DS</c> address minus <c>0x36</c>) in the <c>PLAYER</c> record of the fields the space code uses (docs/ultima2/exe/ULTIMAII-state.md).</summary>
internal static class SpaceOffsets
{
    /// <summary>Worn armour, index 0-6 (<c>[62]</c>).</summary>
    public const int Armour = 0x2c;

    /// <summary>The BRASS BUTTON item (<c>[e1]</c>), item index 11; the plane needs one.</summary>
    public const int BrassButton = 0xab;

    /// <summary>The STRANGE COIN item (<c>[e3]</c>), item index 13; <c>N</c>egate time uses one up.</summary>
    public const int StrangeCoin = 0xad;

    /// <summary>The TRI-LITHIUM item (<c>[e5]</c>), item index 15, packed BCD: the fuel.</summary>
    public const int Fuel = 0xaf;
}
