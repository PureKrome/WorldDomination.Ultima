using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Combat;

/// <summary>What a flash draws (docs/ultima2/exe/ULTIMAII-combat.md, "Flashes").</summary>
public enum FlashShape
{
    /// <summary>Every pixel of the playfield, pixel rows 0 to 159, is inverted (colour c becomes 3 - c): <c>4b26</c>, which XORs <c>0xffff</c> over 0x1900 bytes of each CGA bank (<c>4b35</c>).</summary>
    PlayfieldInversion,

    /// <summary>The 16 x 16 disc <c>CS:5288</c> is XORed over the screen at <see cref="ScreenFlash.X"/>, <see cref="ScreenFlash.Y"/>: <c>4c1e</c>, through <c>5255</c> or <c>523e</c>.</summary>
    Disc
}

/// <summary>
/// A flash the original draws by XOR on the CGA screen and takes away by the same XOR when the tone it surrounds has ended, so it shows for the length of that tone.
/// <see cref="X"/> and <see cref="Y"/> are the disc's pixel position and are 0 for an inversion.
/// </summary>
public readonly record struct ScreenFlash(FlashShape Shape, int X = 0, int Y = 0)
{
    /// <summary>The disc's side in pixels and the tile format's (<c>4c1e</c>: DL = 16 rows of two words).</summary>
    public const int DiscSide = 16;

    /// <summary>The pixel rows the inversion covers (0x1900 bytes of 80 per bank, 80 rows in each).</summary>
    public const int PlayfieldRows = 160;

    /// <summary>The player's cell: the disc <c>5255</c> draws at pixel <c>0x90</c>, <c>0x50</c> (view column 9, row 5).</summary>
    public const int CentreX = 0x90;

    /// <summary>See <see cref="CentreX"/>.</summary>
    public const int CentreY = 0x50;

    // The bitmap at CS:5288 after its "04 10" header: a solid disc in colour 3, four bytes a row. 4c1e XORs it.
    private static readonly byte[] DiscBitmap =
    [
        0x00, 0x0f, 0xf0, 0x00,
        0x00, 0xff, 0xff, 0x00,
        0x03, 0xff, 0xff, 0xc0,
        0x0f, 0xff, 0xff, 0xf0,
        0x0f, 0xff, 0xff, 0xf0,
        0x3f, 0xff, 0xff, 0xfc,
        0x3f, 0xff, 0xff, 0xfc,
        0x3f, 0xff, 0xff, 0xfc,
        0x3f, 0xff, 0xff, 0xfc,
        0x3f, 0xff, 0xff, 0xfc,
        0x3f, 0xff, 0xff, 0xfc,
        0x0f, 0xff, 0xff, 0xf0,
        0x0f, 0xff, 0xff, 0xf0,
        0x03, 0xff, 0xff, 0xc0,
        0x00, 0xff, 0xff, 0x00,
        0x00, 0x0f, 0xf0, 0x00
    ];

    /// <summary>The inversion of the playfield (<c>4b26</c>).</summary>
    public static ScreenFlash Inversion => new(FlashShape.PlayfieldInversion);

    /// <summary>The disc on the player's cell (<c>5255</c>, and <c>523e</c> when both of <c>[19]</c> and <c>[1a]</c> are 0).</summary>
    public static ScreenFlash PlayerDisc => new(FlashShape.Disc, CentreX, CentreY);

    /// <summary>The 64 bytes of the disc, four a row.</summary>
    public static ReadOnlySpan<byte> DiscRows => DiscBitmap;

    /// <summary>
    /// The disc on the cell next to the player in the direction of an attack (<c>523e</c>: <c>[1a]</c> is tested first, then <c>[19]</c>; north is <c>[1a]</c> = -1, south +1,
    /// east <c>[19]</c> = +1, west -1; each is one cell, 16 pixels, from <see cref="PlayerDisc"/>).
    /// </summary>
    public static ScreenFlash DiscToward(Direction direction) => direction switch
    {
        Direction.South => new(FlashShape.Disc, CentreX, CentreY + DiscSide),
        Direction.North => new(FlashShape.Disc, CentreX, CentreY - DiscSide),
        Direction.East => new(FlashShape.Disc, CentreX + DiscSide, CentreY),
        _ => new(FlashShape.Disc, CentreX - DiscSide, CentreY)
    };
}
