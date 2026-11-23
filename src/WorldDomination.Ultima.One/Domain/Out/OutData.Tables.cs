namespace WorldDomination.Ultima.One.Domain.Out;

internal static partial class OutData
{
    /// <summary>The location X coordinates at DS:18c8, indexed by location - 1.</summary>
    internal static ReadOnlySpan<byte> LocationX =>
    [
        0x27, 0x42, 0x19, 0x2e, 0x34, 0x12, 0x46, 0x40, 0x7e, 0x80, 0x94, 0x73,
        0x96, 0x79, 0x96, 0x6d, 0x2a, 0x2c, 0x40, 0x1f, 0x42, 0x25, 0x42, 0x19,
        0x80, 0x65, 0x8e, 0x79, 0x73, 0x95, 0x61, 0x67, 0x28, 0x20, 0x7d, 0x72,
        0x29, 0x1e, 0x7f, 0x87, 0x24, 0x45, 0x60, 0x61, 0x0d, 0x0c, 0x83, 0x62,
        0x30, 0x12, 0x35, 0x3b, 0x1d, 0x0d, 0x3e, 0x27, 0x26, 0x82, 0x64, 0x7c,
        0x9b, 0x93, 0x62, 0x6d, 0x74, 0x88, 0x34, 0x20, 0x19, 0x0e, 0x3f, 0x47,
        0x28, 0x10, 0x2e, 0x77, 0x95, 0x72, 0x6c, 0x8a, 0x9a, 0x69, 0x80, 0x81
    ];

    /// <summary>The location Y coordinates at DS:191c, indexed by location - 1.</summary>
    internal static ReadOnlySpan<byte> LocationY =>
    [
        0x27, 0x29, 0x3d, 0x1c, 0x3f, 0x22, 0x3f, 0x16, 0x24, 0x3f, 0x16, 0x2b,
        0x31, 0x0f, 0x43, 0x3d, 0x77, 0x5c, 0x85, 0x70, 0x6a, 0x8c, 0x58, 0x5e,
        0x75, 0x77, 0x8b, 0x6a, 0x8d, 0x70, 0x8d, 0x64, 0x26, 0x1b, 0x25, 0x1d,
        0x76, 0x7e, 0x74, 0x69, 0x09, 0x0a, 0x21, 0x42, 0x59, 0x7a, 0x57, 0x58,
        0x0b, 0x0d, 0x16, 0x1d, 0x25, 0x2b, 0x31, 0x3c, 0x44, 0x0a, 0x0f, 0x1a,
        0x23, 0x24, 0x2d, 0x32, 0x38, 0x3b, 0x60, 0x63, 0x69, 0x6e, 0x77, 0x78,
        0x81, 0x8c, 0x91, 0x59, 0x5b, 0x64, 0x6b, 0x73, 0x79, 0x7f, 0x8a, 0x92
    ];

    /// <summary>The spawn chance by experience level at DS:16cc (7f0f).</summary>
    internal static ReadOnlySpan<short> SpawnChance =>
    [
        35, 55, 75, 95, 115, 135, 155, 175, 195, 205
    ];

    /// <summary>The spawn strength by monster type at DS:3698 (7f0f).</summary>
    internal static ReadOnlySpan<short> MonsterStrength =>
    [
        4, 6, 8, 10, 1, 2, 4, 6, 8, 2, 4, 6, 8, 9, 10
    ];

    /// <summary>The damage factor read at DS:368c + 2 * ((tile - 19) / 2) (81fc, 0cf3); entries 6 to 14 overlap DS:3698.</summary>
    internal static ReadOnlySpan<short> MonsterDamage =>
    [
        10, 5, 4, 3, 2, 1, 4, 6, 8, 10, 1, 2, 4, 6, 8
    ];

    /// <summary>The monster step chance by vehicle at DS:36e8 (8598).</summary>
    internal static ReadOnlySpan<short> ChaseChance =>
    [
        100, 50, 33, 100, 50, 25, 10, 10
    ];

    /// <summary>The commands per food by vehicle at DS:36f8 (7e80).</summary>
    internal static ReadOnlySpan<short> FoodCadence =>
    [
        2, 3, 3, 4, 5, 6, 11, 0
    ];

    /// <summary>The weapon range by weapon at DS:26de (10c2).</summary>
    internal static ReadOnlySpan<short> WeaponRange =>
    [
        1, 1, 1, 1, 0, 1, 1, 3, 0, 0, 0, 1, 3, 1, 3, 3
    ];

    /// <summary>The attribute selector by landmark (location - 41) at DS:3708 (50c6).</summary>
    internal static ReadOnlySpan<short> LandmarkAttributes =>
    [
        2, 6, 0, 5, 3, 4, 0, 3
    ];

    /// <summary>The four 8 x 8 cursor phases at DS:3a24 (c655), least significant bit leftmost.</summary>
    internal static ReadOnlySpan<byte> CursorShapes =>
    [
        0x66, 0x3c, 0x18, 0x66, 0x66, 0x18, 0x3c, 0x66,
        0x3c, 0x18, 0x66, 0x24, 0x24, 0x66, 0x18, 0x3c,
        0x18, 0x66, 0x24, 0x3c, 0x3c, 0x24, 0x66, 0x18,
        0x66, 0x24, 0x18, 0x18, 0x18, 0x18, 0x3c, 0x66
    ];

    /// <summary>The initial value of the monster axis state word at DS:17a4 (8598).</summary>
    internal const int AxisSeed = 1;

    /// <summary>The interior actors at DS:31dc: 10 layouts of 15 actors, each tile, x, y and hits (-1 is an empty slot).</summary>
    internal static ReadOnlySpan<short> InteriorActors =>
    [
        20, 33, 4, 2000, 22, 35, 12, 1, 17, 1, 6, 500,
        17, 17, 6, 500, 17, 17, 11, 500, 17, 25, 7, 500,
        17, 25, 12, 500, 17, 36, 9, 500, 19, 35, 6, 1,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        20, 25, 4, 2000, 22, 31, 2, 1, 17, 28, 12, 500,
        17, 34, 12, 500, 17, 0, 8, 500, 17, 11, 3, 500,
        17, 22, 1, 500, 17, 28, 1, 500, 17, 33, 5, 500,
        19, 22, 14, 1, -1, 0, 0, 0, -1, 0, 0, 0,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        19, 15, 5, 1, 50, 34, 6, 1, 17, 2, 9, 500,
        17, 16, 16, 500, 17, 18, 2, 500, 17, 20, 8, 500,
        17, 21, 16, 500, 17, 36, 8, 500, 21, 6, 3, 1,
        21, 6, 14, 1, 21, 13, 14, 1, 21, 25, 3, 1,
        21, 25, 12, 1, 21, 32, 3, 1, -1, 0, 0, 0,
        19, 15, 9, 1, 50, 27, 3, 1, 17, 1, 10, 500,
        17, 9, 8, 500, 17, 16, 1, 500, 17, 21, 16, 500,
        17, 36, 7, 500, 21, 4, 16, 1, 21, 5, 3, 1,
        21, 12, 3, 1, 21, 30, 1, 1, 21, 34, 12, 1,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        19, 17, 3, 1, 50, 21, 5, 1, 17, 10, 10, 500,
        17, 15, 15, 500, 17, 22, 15, 500, 17, 23, 9, 500,
        21, 3, 12, 1, 21, 6, 3, 1, 21, 19, 1, 1,
        21, 34, 1, 1, -1, 0, 0, 0, -1, 0, 0, 0,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        19, 19, 12, 1, 50, 24, 3, 1, 17, 1, 7, 500,
        17, 1, 11, 500, 17, 8, 16, 500, 17, 14, 7, 500,
        17, 29, 16, 500, 17, 36, 11, 500, 21, 4, 1, 1,
        21, 12, 1, 1, 21, 17, 1, 1, 21, 22, 1, 1,
        21, 28, 1, 1, 21, 34, 1, 1, -1, 0, 0, 0,
        17, 17, 2, 500, 17, 17, 15, 500, 17, 20, 2, 500,
        17, 20, 15, 500, 21, 12, 8, 1, 21, 25, 8, 1,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        50, 20, 4, 1, 17, 1, 1, 500, 17, 1, 16, 500,
        17, 8, 9, 500, 17, 16, 15, 500, 17, 18, 10, 500,
        17, 21, 15, 500, 17, 29, 9, 500, 17, 36, 1, 500,
        17, 36, 16, 500, 21, 8, 4, 1, 21, 9, 13, 1,
        21, 18, 2, 1, 21, 28, 13, 1, 21, 29, 4, 1,
        19, 31, 14, 1, 50, 27, 6, 1, 17, 4, 11, 500,
        17, 17, 14, 500, 17, 20, 14, 500, 21, 7, 4, 1,
        21, 18, 4, 1, 21, 29, 3, 1, -1, 0, 0, 0,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        -1, 0, 0, 0, -1, 0, 0, 0, -1, 0, 0, 0,
        19, 19, 10, 5, 17, 6, 12, 500, 17, 6, 15, 500,
        17, 7, 7, 500, 17, 9, 5, 500, 17, 28, 17, 500,
        17, 37, 8, 500, 21, 1, 13, 1, 21, 4, 1, 1,
        21, 16, 1, 1, 21, 24, 1, 1, 21, 33, 16, 1,
        21, 34, 1, 1, -1, 0, 0, 0, -1, 0, 0, 0
    ];
}
