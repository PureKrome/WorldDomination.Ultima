using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterEditorTests;

internal static class CharacterEditorFixture
{
    // A record whose every byte differs from its neighbours, so a stray write shows. The readied items are 0.
    internal static byte[] Opaque()
    {
        var bytes = new byte[PlayerRecord.Size];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)(i * 7 + 3);
        }

        foreach (int offset in new[] { 0x2a, 0x2c, 0x2e })
        {
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), 0);
        }

        return bytes;
    }

    internal static void SetWord(byte[] bytes, int offset, int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
