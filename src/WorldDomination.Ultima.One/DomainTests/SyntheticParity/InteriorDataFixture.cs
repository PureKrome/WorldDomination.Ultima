using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

// Invented terrain, people, coordinates and artwork, with DOS table shapes only.
internal static class InteriorDataFixture
{
    private const int Data = 0xd680, Name = 0x3700, ActorTable = 0x31dc;
    private const int Width = 38, Height = 18;

    internal static byte[] Executable(
        int location,
        byte x,
        byte y,
        int layout)
    {
        var bytes = DungeonDataFixture.Create(
            location,
            x,
            y);
        "QA Interior\0"u8.CopyTo(bytes.AsSpan(Data + Name));
        Word(bytes, 0x307c + location * 2, Name);
        // A later duplicate dungeon coordinate must not win.
        bytes[Data + 0x18c8 + 48] = x;
        bytes[Data + 0x191c + 48] = y;
        bytes.AsSpan(Data + ActorTable, 10 * 15 * 8).Fill(0xff);
        int actor = ActorTable + layout * 15 * 8 + 14 * 8;
        Word(bytes, actor, 0x11);
        Word(bytes, actor + 2, layout < 2 ? (ushort)1 : (ushort)20);
        Word(bytes, actor + 4, layout < 2 ? (ushort)9 : (ushort)17);
        Word(bytes, actor + 6, 500);
        return bytes;
    }

    internal static byte[] Layouts()
    {
        var bytes = new byte[10 * Width * Height];
        for (int layout = 0; layout < 10; layout++)
        {
            // Distinct corner in each layout; assert the far side of the fixed viewport.
            Cell(bytes, layout, 37, 17, (byte)(20 + layout));
            if (layout < 2)
            {
                Cell(bytes, layout, 0, 9, 4);
                Cell(bytes, layout, 0, 8, 1);
                Cell(bytes, layout, 0, 7, 0x3f);
                Cell(bytes, layout, 1, 9, 1);
            }
            else
            {
                Cell(bytes, layout, 19, 17, 4);
                Cell(bytes, layout, 19, 16, 0x3f);
                Cell(bytes, layout, 19, 15, 0x33);
                Cell(bytes, layout, 18, 16, 1);
                Cell(bytes, layout, 18, 17, 1);
                Cell(bytes, layout, 20, 17, 1);
            }
        }

        return bytes;
    }

    internal static byte[] Player(byte x, byte y)
    {
        byte[] player = PlayerRecordFixture.Create();
        foreach (int offset in new[] { 0x34, 0xb8 })
        {
            BinaryPrimitives.WriteUInt16LittleEndian(player.AsSpan(offset), x);
            BinaryPrimitives.WriteUInt16LittleEndian(player.AsSpan(offset + 2), y);
        }

        return player;
    }

    internal static byte[] Tiles(VideoAdapter adapter)
    {
        int rowBytes = adapter == VideoAdapter.Cga ? 2 : 4;
        var bytes = new byte[51 * 8 * rowBytes];
        for (int tile = 0; tile < 51; tile++)
        {
            for (int y = 0; y < 8; y++)
            {
                int offset = (tile * 8 + y) * rowBytes;
                int color = tile + y;
                switch (adapter)
                {
                    case VideoAdapter.Cga:
                        bytes[offset] = (byte)((color & 3) << 6 | 0x03);
                        break;
                    case VideoAdapter.Ega:
                        for (int plane = 0; plane < 4; plane++)
                        {
                            bytes[offset + plane] = (byte)(((color >> plane) & 1) << 7 | 0x01);
                        }
                        break;
                    case VideoAdapter.Tandy:
                        bytes[offset] = (byte)((color & 15) << 4 | 0x0e);
                        break;
                }
            }
        }

        return bytes;
    }

    private static void Cell(
        byte[] bytes,
        int layout,
        int x,
        int y,
        byte tile) => bytes[(layout * Width + x) * Height + y] = tile;

    private static void Word(
        byte[] bytes,
        int offset,
        ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(Data + offset), value);
}
