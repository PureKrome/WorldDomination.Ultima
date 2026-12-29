namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// File offsets (<c>DS</c> address minus <c>0x36</c>) inside the 0x100-byte <c>PLAYER</c> record of the fields the world code uses.
/// Evidence: docs/ultima2/exe/ULTIMAII-state.md, "Record layout".
/// </summary>
internal static class PlayerOffsets
{
    /// <summary>Class 0-3 (<c>[47]</c>); the avatar tile is <c>0x78 + 2 * class</c> (<c>080d-0815</c>).</summary>
    public const int Class = 0x11;

    /// <summary>The era number (<c>[49]</c>), the first digit of the map file names.</summary>
    public const int Era = 0x13;

    /// <summary>The map within the era (<c>[4a]</c>): 0 world map, 1 village, 2 town, 3 castle, 4 tower, 5 dungeon.</summary>
    public const int Map = 0x14;

    /// <summary>Hit points (<c>[51]:[52]</c>), 2 BCD bytes, high first.</summary>
    public const int HitPoints = 0x1b;

    /// <summary>Food (<c>[53]-[55]</c>), 3 BCD bytes, high first.</summary>
    public const int Food = 0x1d;

    /// <summary>The first byte death zeroes (<c>[51]</c>); death clears <c>[51]-[59]</c>, nine bytes (<c>0c62-0c7c</c>).</summary>
    public const int DeathClearStart = 0x1b;

    /// <summary>The number of bytes death zeroes.</summary>
    public const int DeathClearLength = 9;

    /// <summary>The saved x (<c>[5a]</c>), binary.</summary>
    public const int SavedX = 0x24;

    /// <summary>The saved y (<c>[5b]</c>), binary.</summary>
    public const int SavedY = 0x25;

    /// <summary>The last key the main loop read (<c>[5d]</c>).</summary>
    public const int LastKey = 0x27;

    /// <summary>The game speed word (<c>[74]</c>), little-endian.</summary>
    public const int Speed = 0x3e;

    /// <summary>The worn armour, 0-6 (<c>[62]</c>).</summary>
    public const int WornArmour = 0x2c;

    /// <summary>Tools (<c>[66]</c>), BCD.</summary>
    public const int Tools = 0x30;

    /// <summary>The parked-rocket flag (<c>[69]</c>).</summary>
    public const int RocketFlag = 0x33;

    /// <summary>The parked-rocket x (<c>[6a]</c>).</summary>
    public const int RocketX = 0x34;

    /// <summary>The parked-rocket y (<c>[6b]</c>).</summary>
    public const int RocketY = 0x35;

    /// <summary>The destination number (<c>[6d]</c>); 0 is Earth, and a non-zero value is never written to disk.</summary>
    public const int Destination = 0x37;

    /// <summary>The era-gate position index (<c>[6e]</c>): 0, 2, 4 or 6.</summary>
    public const int GatePosition = 0x38;

    /// <summary>Turns until the gate moves (<c>[6f]</c>).</summary>
    public const int GateCountdown = 0x39;

    /// <summary>The tile under the gate (<c>[70]</c>).</summary>
    public const int GateUnderTile = 0x3a;

    /// <summary>Item 0, the RING (<c>[d6]</c>).</summary>
    public const int Ring = 0xa0;
}
