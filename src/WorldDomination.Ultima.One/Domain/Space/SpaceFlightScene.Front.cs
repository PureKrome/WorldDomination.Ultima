using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

internal sealed partial class SpaceFlightScene
{
    private const int FighterRows = 19, FighterFrameBytes = 0x1c8;
    private int BeamColor => _assets.Adapter == VideoAdapter.Cga ? 1 : 12;

    internal void DrawFrontFrame()
    {
        Array.Clear(_surface);
        DrawFrame();
    }

    internal void ClearViewport()
    {
        for (int y = 16; y < 144; y++)
        {
            _surface.AsSpan((y * Width + 16) / _pixelsPerByte, 288 / _pixelsPerByte).Clear();
        }
    }

    internal void DrawStar(int x, int y, bool visible) => Pixel(x, y, visible ? White : 0);

    internal void DrawCrosshair(int x, int y, bool visible)
    {
        for (int offset = -2; offset <= 2; offset++)
        {
            DrawStar(x + offset, y, visible);
            DrawStar(x, y + offset, visible);
        }
    }

    // 614e: OR draws, AND with the inverted mask erases; neither is the flight sprite's XOR.
    internal void DrawFighter(int x, int y, int frame, bool visible)
    {
        int pixelsPerByte = _assets.Adapter == VideoAdapter.Ega ? 8 : _pixelsPerByte;
        int rowBytes = FighterFrameBytes / (pixelsPerByte * FighterRows);
        int phaseBytes = rowBytes * FighterRows;
        int start = frame * FighterFrameBytes + x % pixelsPerByte * phaseBytes;
        var sprite = _assets.Fighters.Slice(start, phaseBytes);
        for (int row = 0; row < FighterRows; row++)
        {
            int destination = (y + row) * Width + x / pixelsPerByte * pixelsPerByte;
            var source = sprite.Slice(row * rowBytes, rowBytes);
            if (_assets.Adapter == VideoAdapter.Ega)
            {
                DrawPlanarFighterRow(destination, source, visible);
            }
            else
            {
                var packed = _surface.AsSpan(destination / pixelsPerByte, rowBytes);
                for (int i = 0; i < rowBytes; i++)
                {
                    packed[i] = visible ? (byte)(packed[i] | source[i]) : (byte)(packed[i] & ~source[i]);
                }
            }
        }
    }

    // The CPU reads plane zero, performs OR/AND, and writes the resulting byte to all enabled planes.
    private void DrawPlanarFighterRow(int destination, ReadOnlySpan<byte> source, bool visible)
    {
        for (int bit = 0; bit < source.Length * 8; bit++)
        {
            ref byte pixel = ref _surface[destination + bit];
            bool stencil = (source[bit / 8] & (0x80 >> (bit & 7))) != 0;
            bool planeZero = (pixel & 1) != 0;
            pixel = (visible ? planeZero || stencil : planeZero && !stencil) ? (byte)15 : (byte)0;
        }
    }

    // 583a: step on the major axis; an exact error tie takes the diagonal.
    internal void DrawBeam((int X, int Y) start, (int X, int Y) end, bool visible)
    {
        var (x, y) = start;
        int dx = Math.Abs(end.X - x), dy = Math.Abs(end.Y - y);
        int sx = Math.Sign(end.X - x), sy = Math.Sign(end.Y - y);
        bool horizontal = dx >= dy;
        int major = Math.Max(dx, dy), minor = Math.Min(dx, dy);
        int error = 2 * minor - major;
        for (int i = 0; i <= major; i++)
        {
            Pixel(x, y, visible ? BeamColor : 0);
            bool diagonal = error >= 0;
            x += horizontal || diagonal ? sx : 0;
            y += !horizontal || diagonal ? sy : 0;
            error += 2 * (diagonal ? minor - major : minor);
        }
    }
}
