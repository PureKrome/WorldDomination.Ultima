using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

internal static class SpaceFlightFixture
{
    // The sprite banks are synthetic (the real .BIN files are never in the repository); every other SPACE value
    // is the ported DOS data (SpaceTexts, SpaceData).
    internal static SpaceAssets Assets(VideoAdapter adapter) =>
        SpaceAssets.Load(adapter, (name, size) => name.EndsWith("FIGHT.BIN", StringComparison.Ordinal)
            ? FighterBank(adapter, size)
            : Bank(adapter, size));

    internal static SpaceAssets Cga() => Assets(VideoAdapter.Cga);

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

    private static byte[] FighterBank(VideoAdapter adapter, int size)
    {
        var bank = new byte[size];
        var (phases, bits) = adapter switch
        {
            VideoAdapter.Cga => (4, 2),
            VideoAdapter.Ega => (8, 1),
            _ => (2, 4)
        };
        const int frameBytes = 0x1c8;
        for (int frame = 0; frame < 7; frame++)
        {
            for (int phase = 0; phase < phases; phase++)
            {
                int pixel = phase + frame;
                int address = frame * frameBytes + phase * frameBytes / phases + pixel / phases;
                bank[address] = (byte)(((1 << bits) - 1) << (8 - (pixel % phases + 1) * bits));
            }
        }

        return bank;
    }

    internal static void Word(byte[] bytes, int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), value);
}
