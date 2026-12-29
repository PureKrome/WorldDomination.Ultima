// U1Assets: decode Ultima I (1986 DOS) graphics/map files and render them to PNG, to verify the
// formats documented in docs/ultima1/formats.md.
// Usage: dotnet run tools/U1Assets.cs -- <gameDir> <outDir> [cga|ega|t1k ...]
// Writes: tiles_<v>.png, towntiles_<v>.png, map_<v>.png, town<N>_<v>.png, castle16.png, castle4.png, map_stats.txt

using System.IO.Compression;

if (args.Length < 2) { Console.WriteLine("usage: U1Assets <gameDir> <outDir> [cga|ega|t1k ...]"); return; }
string game = args[0], outDir = args[1];
var variants = args.Length > 2 ? args[2..] : ["cga", "ega", "t1k"];
Directory.CreateDirectory(outDir);

foreach (var v in variants)
{
    var tiles = Tiles.Load(Path.Combine(game, $"{v.ToUpper()}TILES.BIN"), v, 16);
    var town  = Tiles.Load(Path.Combine(game, $"{v.ToUpper()}TOWN.BIN"), v, 8);
    Png.Write(Path.Combine(outDir, $"tiles_{v}.png"), Tiles.Sheet(tiles, 16, 13, 3));
    Png.Write(Path.Combine(outDir, $"towntiles_{v}.png"), Tiles.Sheet(town, 8, 17, 4));
    Png.Write(Path.Combine(outDir, $"map_{v}.png"), World.RenderMap(File.ReadAllBytes(Path.Combine(game, "MAP.BIN")), tiles));
    var tcd = File.ReadAllBytes(Path.Combine(game, "TCD.BIN"));
    for (int n = 0; n < 10; n++)
    {
        Png.Write(Path.Combine(outDir, $"town{n}_{v}.png"), World.RenderTown(tcd, n, town, 2));
    }

    Console.WriteLine($"{v}: {tiles.Count} map tiles, {town.Count} town tiles");
}
Png.Write(Path.Combine(outDir, "castle16.png"), Pictures.Castle16(File.ReadAllBytes(Path.Combine(game, "CASTLE.16"))));
Png.Write(Path.Combine(outDir, "castle4.png"), Pictures.Castle4(File.ReadAllBytes(Path.Combine(game, "CASTLE.4"))));
UltimaExe.Extract(File.ReadAllBytes(Path.Combine(game, "ULTIMA.EXE")), File.ReadAllBytes(Path.Combine(game, "CASTLE.16")), outDir);
File.WriteAllText(Path.Combine(outDir, "map_stats.txt"), World.Stats(File.ReadAllBytes(Path.Combine(game, "MAP.BIN")), File.ReadAllBytes(Path.Combine(game, "TCD.BIN"))));
Console.WriteLine($"Written to {Path.GetFullPath(outDir)}");

/// <summary>An image of palette indices (0-15).</summary>
record Img(int W, int H, byte[] Px)
{
    public Img(int w, int h) : this(w, h, new byte[w * h]) { }
    public void Blit(Img src, int x0, int y0, int scale = 1)
    {
        for (int y = 0; y < src.H * scale; y++)
        {
            for (int x = 0; x < src.W * scale; x++)
            {
                Px[(y0 + y) * W + x0 + x] = src.Px[(y / scale) * src.W + x / scale];
            }
        }
    }
}

static class Palette
{
    // Standard CGA/EGA 16 colours (OUT.EXE programs the EGA palette registers to 00-07,38-3F = these).
    public static readonly uint[] Ega =
    [
        0x000000, 0x0000AA, 0x00AA00, 0x00AAAA, 0xAA0000, 0xAA00AA, 0xAA5500, 0xAAAAAA,
        0x555555, 0x5555FF, 0x55FF55, 0x55FFFF, 0xFF5555, 0xFF55FF, 0xFFFF55, 0xFFFFFF,
    ];
    // CGA mode 4, palette 1, low intensity, background black: 0 black, 1 cyan, 2 magenta, 3 light grey.
    public static readonly byte[] CgaToEga = [0, 3, 5, 7];

    /// <summary>EGA 6-bit colour (bits: 0 B, 1 G, 2 R, 3 b, 4 g, 5 r; capitals = 2/3 intensity, lower = 1/3).</summary>
    public static uint FromEga6(byte v)
    {
        uint Ch(int hi, int lo) => (uint)(((v >> hi) & 1) * 0xAA + ((v >> lo) & 1) * 0x55);
        return Ch(2, 5) << 16 | Ch(1, 4) << 8 | Ch(0, 3);
    }
}

static class Tiles
{
    /// <summary>
    /// cga: 2 bpp, 4 px/byte, MSB = left pixel, rows linear.
    /// t1k: 4 bpp, 2 px/byte, high nibble = left pixel, rows linear.
    /// ega: planar; each row = 4 planes x (size/8) bytes, plane 0 first; bit 7 of first byte = left pixel.
    /// </summary>
    public static List<Img> Load(string path, string variant, int size)
    {
        var d = File.ReadAllBytes(path);
        int bytesPerTile = variant == "cga" ? size * size / 4 : size * size / 2;
        var list = new List<Img>();
        for (int t = 0; t + bytesPerTile <= d.Length; t += bytesPerTile)
        {
            var img = new Img(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    img.Px[y * size + x] = variant switch
                    {
                        "cga" => Palette.CgaToEga[(d[t + y * size / 4 + x / 4] >> (6 - 2 * (x % 4))) & 3],
                        "t1k" => (byte)((d[t + y * size / 2 + x / 2] >> (x % 2 == 0 ? 4 : 0)) & 0xF),
                        _ => EgaPixel(d, t + y * size / 2, size / 8, x),
                    };
                }
            }

            list.Add(img);
        }
        return list;
    }

    static byte EgaPixel(byte[] d, int row, int bytesPerPlane, int x)
    {
        int c = 0;
        for (int p = 0; p < 4; p++)
        {
            if ((d[row + p * bytesPerPlane + x / 8] & (0x80 >> (x % 8))) != 0)
            {
                c |= 1 << p;
            }
        }

        return (byte)c;
    }

    /// <summary>Tile sheet with a 1px grid; each tile scaled up.</summary>
    public static Img Sheet(List<Img> tiles, int size, int perRow, int scale)
    {
        int cell = size * scale + 1, rows = (tiles.Count + perRow - 1) / perRow;
        var img = new Img(perRow * cell + 1, rows * cell + 1);
        Array.Fill(img.Px, (byte)8);
        for (int i = 0; i < tiles.Count; i++)
        {
            img.Blit(tiles[i], 1 + (i % perRow) * cell, 1 + (i / perRow) * cell, scale);
        }

        return img;
    }
}

static class World
{
    public const int MapW = 168, MapH = 156, TownW = 38, TownH = 18;

    /// <summary>Overworld tile at (x,y): 84 bytes per row, even x = high nibble. Nibbles above 4 skip tiles 5 and 8 (OUT 1000:a37d).</summary>
    public static int MapTile(byte[] map, int x, int y)
    {
        int b = map[y * (MapW / 2) + x / 2];
        int v = x % 2 == 0 ? b >> 4 : b & 0xF;
        if (v > 4) { v++; if (v == 8)
            {
                v++;
            }
        }
        return v;
    }

    public static Img RenderMap(byte[] map, List<Img> tiles)
    {
        var img = new Img(MapW * 16, MapH * 16);
        for (int y = 0; y < MapH; y++)
        {
            for (int x = 0; x < MapW; x++)
            {
                img.Blit(tiles[MapTile(map, x, y)], x * 16, y * 16);
            }
        }

        return img;
    }

    /// <summary>TCD.BIN: 10 maps of 684 bytes, column-major: offset = map*684 + x*18 + y (OUT uses [ad42]*0x2ac + [ad3e]*0x12 + [ad40]).</summary>
    public static int TownTile(byte[] tcd, int n, int x, int y) => tcd[n * TownW * TownH + x * TownH + y];

    public static Img RenderTown(byte[] tcd, int n, List<Img> tiles, int scale)
    {
        var img = new Img(TownW * 8 * scale, TownH * 8 * scale);
        for (int y = 0; y < TownH; y++)
        {
            for (int x = 0; x < TownW; x++)
            {
                int t = TownTile(tcd, n, x, y);
                if (t < tiles.Count)
                {
                    img.Blit(tiles[t], x * 8 * scale, y * 8 * scale, scale);
                }
            }
        }

        return img;
    }

    public static string Stats(byte[] map, byte[] tcd)
    {
        var sw = new StringWriter();
        var counts = new SortedDictionary<int, int>();
        for (int y = 0; y < MapH; y++)
        {
            for (int x = 0; x < MapW; x++)
        { int t = MapTile(map, x, y); counts[t] = counts.GetValueOrDefault(t) + 1; }
        }

        sw.WriteLine("Overworld tile counts (tile id: count):");
        foreach (var (t, c) in counts)
        {
            sw.WriteLine($"  {t,2}: {c}");
        }

        var tc = new SortedDictionary<int, int>();
        foreach (var b in tcd)
        {
            tc[b] = tc.GetValueOrDefault(b) + 1;
        }

        sw.WriteLine("TCD.BIN byte value counts:");
        foreach (var (t, c) in tc)
        {
            sw.WriteLine($"  {t,3}: {c}");
        }

        return sw.ToString();
    }
}

static class Pictures
{
    /// <summary>CASTLE.16: 320x200, 4 bpp, high nibble = left, 160 bytes per row.</summary>
    public static Img Castle16(byte[] d)
    {
        var img = new Img(320, 200);
        for (int i = 0; i < 320 * 200; i++)
        {
            img.Px[i] = (byte)((d[i / 2] >> (i % 2 == 0 ? 4 : 0)) & 0xF);
        }

        return img;
    }

    /// <summary>CASTLE.4: raw CGA video memory. Even rows at 0x0000, odd rows at 0x2000, 80 bytes per row.</summary>
    public static Img Castle4(byte[] d)
    {
        var img = new Img(320, 200);
        for (int y = 0; y < 200; y++)
        {
            for (int x = 0; x < 320; x++)
            {
                int b = d[(y % 2) * 0x2000 + (y / 2) * 80 + x / 4];
                img.Px[y * 320 + x] = Palette.CgaToEga[(b >> (6 - 2 * (x % 4))) & 3];
            }
        }

        return img;
    }
}

/// <summary>Graphics embedded in ULTIMA.EXE (see docs/ultima1/exe/ULTIMA.EXE.md). Addresses are DS offsets.</summary>
static class UltimaExe
{
    public static void Extract(byte[] exe, byte[] castle16, string outDir)
    {
        // DS = load segment + the immediate in the first instruction (mov ax,DGROUP at load module start 0x200).
        int ds = 0x200 + BitConverter.ToUInt16(exe, 0x201) * 16;
        int W(int off) => BitConverter.ToUInt16(exe, ds + off);

        // Logo: 64 rows x 275 cols of ASCII art ('*' = pixel). Cols 0-197 via pointer table DS:3262, 198-274 via DS:4320.
        bool Logo(int row, int col)
        {
            int p = col < 198 ? W(0x3262 + 2 * row) + col : W(0x4320 + 2 * row) + col - 198;
            return exe[ds + p] == (byte)'*';
        }
        var logo = new Img(275, 64);
        for (int r = 0; r < 64; r++)
        {
            for (int c = 0; c < 275; c++)
            {
                if (Logo(r, c))
                {
                    logo.Px[r * 275 + c] = 9;
                }
            }
        }

        Png.Write(Path.Combine(outDir, "ultima_logo.png"), Scale(logo, 2));

        // Flag animation frames: 3 x (7 rows x 8 bytes, 7 used) at DS:0124/0164/01a4. 0 -> colour 11, else colour 10 (EGA/Tandy).
        var flags = new Img(3 * 9 * 8, 7 * 8);
        Array.Fill(flags.Px, (byte)8);
        for (int f = 0; f < 3; f++)
        {
            for (int r = 0; r < 7; r++)
            {
                for (int c = 0; c < 7; c++)
                {
                    byte col = exe[ds + 0x124 + f * 0x40 + r * 8 + c] == 0 ? (byte)11 : (byte)10;
                    for (int y = 0; y < 8; y++)
                    {
                        for (int x = 0; x < 8; x++)
                        {
                            flags.Px[(r * 8 + y) * flags.W + f * 72 + c * 8 + x] = col;
                        }
                    }
                }
            }
        }

        Png.Write(Path.Combine(outDir, "ultima_flags.png"), flags);

        // Castle picture with the palette show_castle_animated programs (DS:49bc, 16 EGA 6-bit colour values).
        var castlePal = new uint[16];
        for (int i = 0; i < 16; i++)
        {
            castlePal[i] = Palette.FromEga6(exe[ds + 0x49bc + i]);
        }

        Png.Write(Path.Combine(outDir, "castle16_castle_palette.png"), Pictures.Castle16(castle16), castlePal);

        // Fizzle dissolve exactly as fizzle_dissolve/dissolve_plot_cell: box (21,20)-(297,83) -> 31 rows x 69 cols of
        // cells; each cell = 4 columns (col + k*69) x 2 rows (row, row+31). Galois LFSR, taps from DS:43a0.
        const int rows = 31, cols = 69, x0 = 0x14, y0 = 0x14;
        int bits = 0; for (int n = rows * cols - 1; n != 0; n >>= 1)
        {
            bits++;
        }

        uint taps = (uint)W(0x43a0 + (bits - 2) * 2);
        var screen = new Img(320, 100);
        var order = new List<int>();
        uint v = 1;
        do
        {
            if (v / cols < rows)
            {
                order.Add((int)v);
            }

            v = (v & 1) != 0 ? (v >> 1) ^ taps : v >> 1;
        } while (v != 1);
        void Plot(int cell)
        {
            int row = cell / cols, col = cell % cols;
            for (int k = 0; k < 4; k++)
            {
                for (int half = 0; half < 2; half++)
                {
                    int lc = col + k * cols, lr = row + half * rows;
                    if (lc < 275 && Logo(lr, lc))
                    {
                        screen.Px[(y0 + lr) * 320 + x0 + lc] = 9;
                    }
                }
            }
        }
        int done = 0;
        foreach (var pct in new[] { 10, 50, 100 })
        {
            for (; done < order.Count * pct / 100; done++)
            {
                Plot(order[done]);
            }

            Png.Write(Path.Combine(outDir, $"ultima_fizzle_{pct:D3}.png"), Scale(screen, 2));
        }
        // The LFSR never produces 0, so cell 0 is never drawn: the game adds its one lit pixel by hand.
        screen.Px[0x33 * 320 + 0x59] = 12;
        Png.Write(Path.Combine(outDir, "ultima_fizzle_fixup.png"), Scale(screen, 2));
        Console.WriteLine($"ULTIMA.EXE: logo, flags, castle palette, fizzle ({order.Count} cells, {bits}-bit LFSR, taps 0x{taps:X})");
    }

    static Img Scale(Img src, int s)
    {
        var img = new Img(src.W * s, src.H * s);
        img.Blit(src, 0, 0, s);
        return img;
    }
}

static class Png
{
    public static void Write(string path, Img img, uint[]? palette = null)
    {
        palette ??= Palette.Ega;
        using var fs = File.Create(path);
        fs.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var ihdr = new byte[13];
        BE(ihdr, 0, img.W); BE(ihdr, 4, img.H);
        ihdr[8] = 8; ihdr[9] = 2; // 8-bit RGB
        Chunk(fs, "IHDR", ihdr);
        var raw = new MemoryStream();
        for (int y = 0; y < img.H; y++)
        {
            raw.WriteByte(0);
            for (int x = 0; x < img.W; x++)
            {
                uint c = palette[img.Px[y * img.W + x] & 0xF];
                raw.WriteByte((byte)(c >> 16)); raw.WriteByte((byte)(c >> 8)); raw.WriteByte((byte)c);
            }
        }
        var z = new MemoryStream();
        using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true))
        {
            raw.WriteTo(zs);
        }

        Chunk(fs, "IDAT", z.ToArray());
        Chunk(fs, "IEND", []);
    }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
        var td = new byte[4 + data.Length];
        for (int i = 0; i < 4; i++)
        {
            td[i] = (byte)type[i];
        }

        data.CopyTo(td, 4);
        s.Write(td);
        var crc = new byte[4]; BE(crc, 0, (int)Crc(td)); s.Write(crc);
    }

    static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

    static uint Crc(byte[] d)
    {
        uint c = 0xFFFFFFFF;
        foreach (var b in d)
        {
            c ^= b;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            }
        }
        return ~c;
    }
}
