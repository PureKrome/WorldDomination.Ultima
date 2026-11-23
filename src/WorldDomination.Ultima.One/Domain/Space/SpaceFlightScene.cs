using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

// One surface for scenery, parked ships, exhaust and ship collision. EGA stores decoded plane bits per pixel.
internal sealed partial class SpaceFlightScene
{
    internal const int Width = 320, Height = 200;
    private readonly SpaceAssets _assets;
    private readonly int _pixelsPerByte, _bitsPerPixel;
    private readonly byte[] _surface;
    private bool _decorBar;

    internal SpaceFlightScene(SpaceAssets assets)
    {
        _assets = assets;
        _pixelsPerByte = assets.Adapter switch { VideoAdapter.Cga => 4, VideoAdapter.Tandy => 2, _ => 1 };
        _bitsPerPixel = 8 / _pixelsPerByte;
        _surface = new byte[Width * Height / _pixelsPerByte];
    }

    private int White => _pixelsPerByte == 4 ? 3 : 15;

    internal void DrawScenery(SpaceSector sector, bool home)
    {
        ClearSurface();
        DrawFrame();
        if (home)
        {
            DrawPattern(60, 75, 21, 18, SpaceData.EarthPattern, _pixelsPerByte == 4 ? [0, 1, 1, 2, 3] : [0, 1, 1, 10, 7]);
        }

        if (sector.Hazard is (not 0, _) hazard)
        {
            DrawPattern(hazard.X, hazard.Y, 19, 18, SpaceData.HazardPattern, _pixelsPerByte == 4 ? [0, 3, 2] : [0, 14, 12]);
        }

        if (sector.Station is (not 0, _) station)
        {
            DrawPattern(station.X, station.Y, 20, 20, SpaceData.StationPattern, [0, White]);
        }
    }

    private void DrawFrame()
    {
        int color = _pixelsPerByte == 4 ? White : 7;
        for (int y = 8; y < 152; y++)
        {
            for (int x = 8; x < 312; x++)
            {
                if (y is < 16 or >= 144 || x is < 16 or >= 304)
                {
                    Pixel(x, y, color);
                }
            }
        }

        for (int i = 1; i < 20; i++)
        {
            int x = i * 15 + 10;
            Pixel(x, 10, 0);
            Pixel(x, 13, 0);
            Pixel(x, 146, 0);
            Pixel(x, 149, 0);
        }

        for (int i = 1; i < 10; i++)
        {
            int y = i * 15 + 3;
            Pixel(10, y, 0);
            Pixel(13, y, 0);
            Pixel(306, y, 0);
            Pixel(309, y, 0);
        }
    }

    private void DrawPattern(int x, int y, int width, int height, ReadOnlySpan<byte> pattern, ReadOnlySpan<int> colors)
    {
        for (int row = 0; row < height; row++)
        {
            for (int col = 0; col < width; col++)
            {
                int color = colors[pattern[row * width + col]];
                if (color != 0)
                {
                    Pixel(x + col, y + row, color);
                }
            }
        }
    }

    internal bool DrawShip(int type, SpaceHeading heading, int x, int y) =>
        _assets.Adapter == VideoAdapter.Ega
            ? DrawPlanarShip(type, heading, x, y)
            : SpacePackedBlitter.Draw(_assets.Adapter, _assets.Ships, _surface, type, heading, (x, y));

    // 603e/6136: DOS reads plane zero for the TEST, then XORs the CPU mask into all four latched planes.
    private bool DrawPlanarShip(int type, SpaceHeading heading, int x, int y)
    {
        const int rows = 19, rowBytes = 4, phaseBytes = rows * rowBytes, blockBytes = 8 * phaseBytes;
        int start = (type * 4 + (int)heading) * blockBytes + (x & 7) * phaseBytes;
        ReadOnlySpan<byte> sprite = _assets.Ships.Slice(start, phaseBytes);
        bool overlap = false;
        for (int row = 0; row < rows; row++)
        {
            if (y + row is < 18 or > 141)
            {
                continue;
            }

            int destination = (y + row) * Width + (x & ~7);
            for (int bit = 0; bit < rowBytes * 8; bit++)
            {
                if ((sprite[row * rowBytes + bit / 8] & (0x80 >> (bit & 7))) != 0)
                {
                    overlap |= (_surface[destination + bit] & 1) != 0;
                    _surface[destination + bit] ^= 15;
                }
            }
        }

        return overlap;
    }

    internal void ToggleExhaust(int type, SpaceHeading heading, int x, int y)
    {
        int accent = _assets.Adapter switch { VideoAdapter.Cga => 2, VideoAdapter.Ega => 1, _ => 12 };
        bool horizontal = heading is SpaceHeading.Left or SpaceHeading.Right;
        bool positive = heading is SpaceHeading.Left or SpaceHeading.Up;
        int tailStart = (horizontal, positive, type) switch
        {
            (_, true, 0) => 19,
            (true, true, _) => 17,
            (false, true, _) => 18,
            (false, false, not 0) => 0,
            _ => -1
        };
        switch (type)
        {
            case 0:
                PaintShuttle(horizontal, Plot);
                break;
            case 1:
                for (int i = 0; i < 4; i++)
                {
                    Plot(0, 7 + i, false);
                }

                Plot(1, 8, false);
                Plot(1, 9, false);
                for (int i = 0; i < 6; i++)
                {
                    Plot(2, 6 + i, false);
                }

                break;
            case 2:
                PaintHeavyShip(horizontal, Plot);
                break;
        }

        void Plot(int depth, int side, bool white)
        {
            int tail = tailStart + (positive ? depth : -depth);
            int px = x + (horizontal ? tail : side);
            int py = y + (horizontal ? side : tail);
            if (px is > 20 and < 300 && py is > 18 and < 141)
            {
                Pixel(px, py, white ? White : accent, xor: true);
            }
        }
    }

    // 281f, 2b7b and 2ec1: exhaust uses XOR pixels, not flight-bank sprites.
    private static void PaintShuttle(bool horizontal, Action<int, int, bool> plot)
    {
        for (int jet = 0; jet < 2; jet++)
        {
            int axis = (horizontal ? 4 : 5) + jet * 7;
            for (int i = 0; i < 3; i++)
            {
                plot(0, axis + i, false);
            }

            plot(1, axis + 1 - jet, true);
            plot(1, axis + 2 - jet, true);
            plot(2, axis + 2 - jet * 2, false);
        }
    }

    private static void PaintHeavyShip(bool horizontal, Action<int, int, bool> plot)
    {
        int side = horizontal ? 1 : 0;
        for (int depth = 0; depth < 2; depth++)
        {
            plot(depth, side, false);
            plot(depth, side + 1, false);
            plot(depth, side + 14, false);
            plot(depth, side + 15, false);
        }

        for (int i = 0; i < 4; i++)
        {
            plot(0, side + 6 + i, false);
        }

        plot(1, side + 5, false);
        plot(1, side + 10, false);
    }

    internal void CopyPixels(Span<byte> pixels)
    {
        if (_pixelsPerByte == 1)
        {
            _surface.AsSpan().CopyTo(pixels);
            return;
        }

        for (int i = 0; i < Width * Height; i++)
        {
            int shift = Shift(i);
            pixels[i] = (byte)((_surface[i / _pixelsPerByte] >> shift) & White);
        }
    }

    private void Pixel(int x, int y, int color, bool xor = false)
    {
        int index = y * Width + x;
        int shift = Shift(index);
        ref byte cell = ref _surface[index / _pixelsPerByte];
        cell = xor ? (byte)(cell ^ (color << shift)) : (byte)((cell & ~(White << shift)) | (color << shift));
    }

    private int Shift(int pixel) => (_pixelsPerByte - 1 - pixel % _pixelsPerByte) * _bitsPerPixel;
}
