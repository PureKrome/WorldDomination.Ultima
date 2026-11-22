using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE 603e–612f. The packed surface represents the displayed rows, without the physical VRAM bank interleave.
internal static class SpacePackedBlitter
{
    private const int ScreenWidth = 320, ScreenHeight = 200;
    private const int ShipTypes = 3, Headings = 4, BlockBytes = 0x260;
    private const int SpriteHeight = 19, MinRow = 18, MaxRow = 141;
    private const int CgaPixelsPerByte = 4, TandyPixelsPerByte = 2;
    private const int CgaRowBytes = 8, TandyRowBytes = 16;

    internal static bool Draw(
        VideoAdapter adapter,
        ReadOnlySpan<byte> bank,
        Span<byte> surface,
        int shipType,
        SpaceHeading heading,
        (int X, int Y) position)
    {
        var (pixelsPerByte, rowBytes) = adapter switch
        {
            VideoAdapter.Cga => (CgaPixelsPerByte, CgaRowBytes),
            VideoAdapter.Tandy => (TandyPixelsPerByte, TandyRowBytes),
            _ => throw new ArgumentOutOfRangeException(nameof(adapter))
        };
        int stride = ScreenWidth / pixelsPerByte;
        int column = position.X / pixelsPerByte;
        ArgumentOutOfRangeException.ThrowIfNegative(position.X);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(column + rowBytes, stride);
        ArgumentOutOfRangeException.ThrowIfNegative(shipType);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(shipType, ShipTypes);
        ArgumentOutOfRangeException.ThrowIfNegative((int)heading);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((int)heading, Headings);
        if (bank.Length != ShipTypes * Headings * BlockBytes || surface.Length != stride * ScreenHeight)
        {
            throw new ArgumentException("SPACE requires a complete flight sprite bank and packed surface.");
        }

        int phase = position.X % pixelsPerByte;
        int variant = shipType * Headings + (int)heading;
        int start = variant * BlockBytes + phase * rowBytes * SpriteHeight;
        return PaintRows(
            bank.Slice(start, rowBytes * SpriteHeight),
            surface,
            position.Y,
            column,
            rowBytes,
            stride);
    }

    private static bool PaintRows(
        ReadOnlySpan<byte> sprite,
        Span<byte> surface,
        int y,
        int column,
        int rowBytes,
        int stride)
    {
        bool overlaps = false;
        for (int row = 0; row < SpriteHeight; row++)
        {
            if (y + row is < MinRow or > MaxRow)
            {
                continue;
            }

            var destination = surface.Slice((y + row) * stride + column, rowBytes);
            var source = sprite.Slice(row * rowBytes, rowBytes);
            for (int i = 0; i < rowBytes; i++)
            {
                overlaps |= (destination[i] & source[i]) != 0;
                destination[i] ^= source[i];
            }
        }

        return overlaps;
    }
}
