using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

internal static class SpaceFlightFixture
{
    internal static SpaceAssets Assets(VideoAdapter adapter, bool berthInFlightPath = false)
    {
        var image = Executable(berthInFlightPath);
        return SpaceAssets.Load(adapter, (name, size) => name == "SPACE.EXE" ? image : Bank(adapter, size));
    }

    internal static byte[] Executable(bool berthInFlightPath = false)
    {
        const int data = 0x74d0;
        var file = new byte[39824];
        Word(file, 0, 0x5a4d);
        Word(file, 8, 32);
        file[0x200] = 0xb8;
        Word(file, 0x201, 0x72d);
        Word(file, data + 0x22e, 1);
        Word(file, data + 0x4da, 1);
        // One Earth pixel in the shuttle's path; the rest of the pattern is transparent.
        Word(file, data + 0x7fa + 2 * (21 * 15 + 20), 1);
        for (int i = 0; i < 12; i++)
        {
            Word(file, data + 0xaee + 2 * i, (short)(i * 3));
            Word(file, data + 0xb06 + 2 * i, 12);
        }

        if (berthInFlightPath)
        {
            Word(file, data + 0xaee + 6, 50);
            Word(file, data + 0xb06 + 6, -10);
        }

        return file;
    }

    private static byte[] Bank(VideoAdapter adapter, int size)
    {
        var bank = new byte[size];
        var (phases, bytesPerRow, bits) = adapter switch
        {
            VideoAdapter.Cga => (4, 8, 2),
            VideoAdapter.Ega => (8, 4, 1),
            _ => (2, 16, 4)
        };
        for (int variant = 0; variant < 12; variant++)
        {
            for (int phase = 0; phase < phases; phase++)
            {
                // CGA/Tandy use all color bits; in EGA this is the write mask.
                bank[variant * 0x260 + phase * bytesPerRow * 19] =
                    (byte)(((1 << bits) - 1) << (8 - (phase + 1) * bits));
            }
        }

        return bank;
    }

    internal static void Word(byte[] bytes, int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), value);
}
