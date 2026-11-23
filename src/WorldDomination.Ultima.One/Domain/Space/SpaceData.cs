namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE.EXE flight tables, ported verbatim (decision U1-16: the executable is never read). Each table carries its DOS
// data-segment offset.
internal static partial class SpaceData
{
    // DS:0c9e: BIOS retrace waits per front-view speed; speeds 1-8 are used (word 0 is zero).
    private static readonly short[] RetraceCounts = [0, 8, 7, 6, 5, 4, 3, 2, 1];

    // DS:0aee and DS:0b06: berth X and Y offsets from the station, indexed by berth * 3 + ship type (063a, 07e2, 0838).
    private static readonly short[] BerthX = [-17, -15, -15, 18, 18, 18, 0, 1, 2, 0, 1, 2];
    private static readonly short[] BerthY = [1, 1, 1, 1, 1, 1, -17, -16, -16, 18, 17, 17];

    // 2326-234c: the seven fighter frames' hit-box bounds, one word per frame.
    private static readonly short[] HitLeft = [1, 1, 1, 1, 0, 0, 0]; // DS:0212
    private static readonly short[] HitTop = [5, 5, 4, 4, 3, 2, 1]; // DS:0220
    private static readonly short[] HitRight = [5, 6, 8, 10, 12, 16, 18]; // DS:01f6
    private static readonly short[] HitBottom = [4, 6, 8, 10, 12, 14, 18]; // DS:0204

    // DS:2686: the blinking cursor is five 8 x 8 bitmaps (8 bytes each, least significant bit leftmost); the fifth is blank.
    private static ReadOnlySpan<byte> CursorBitmaps =>
    [
        0x66, 0x3c, 0x18, 0x66, 0x66, 0x18, 0x3c, 0x66,
        0x3c, 0x18, 0x66, 0x24, 0x24, 0x66, 0x18, 0x3c,
        0x18, 0x66, 0x24, 0x3c, 0x3c, 0x24, 0x66, 0x18,
        0x66, 0x24, 0x18, 0x18, 0x18, 0x18, 0x3c, 0x66,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
    ];

    // 6ad8: one of the five cursor bitmaps, one byte a row.
    internal static ReadOnlySpan<byte> CursorFrame(int frame) => CursorBitmaps.Slice(frame * 8, 8);

    // 2326-234c: the frame's hit box.
    internal static SpaceHitBox FighterHitBox(int frame) =>
        new(HitLeft[frame], HitTop[frame], HitRight[frame], HitBottom[frame]);

    // 3330: BIOS retrace waits for a front-view speed.
    internal static int Retraces(int speed) => RetraceCounts[speed];

    // 063a, 07e2, 0838: the berth's offset from the station depends on the berth and the ship type.
    internal static (int X, int Y) BerthOffset(int type, int index) =>
        (BerthX[index * 3 + type], BerthY[index * 3 + type]);
}
