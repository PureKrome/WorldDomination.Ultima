using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

/// <summary>
/// Synthetic message strings at the OUT.EXE data segment offsets the port reads. Each text is its own offset in
/// a hash sign, for example "#18d"; no game text is used.
/// </summary>
internal static class OutMessageFixture
{
    private const int Data = 0xd680, BlockedTable = 0x37ae, AttributeTable = 0x28aa, AttributeNames = 0x3500;
    private const int RaceNames = 0x3580, ClassNames = 0x35c0;

    /// <summary>The text at DS:2686 between a Ready menu letter and the name.</summary>
    internal const string Separator = ") ";

    private static readonly int[] Offsets =
    [
        0x18d, 0x192, 0x19c, 0x1a5, 0x1ac, 0x1b2, 0x1be, 0x1c7, 0x1d8, 0x1e1, 0x2e1, 0x2e8, 0x85d, 0xb82, 0xb8d, 0xb9d,
        0x16f0, 0x16fd, 0x170e, 0x1729, 0x1738, 0x1746, 0x267e, 0x2689, 0x2692, 0x269b, 0x26a3, 0x26be,
        0x3962, 0x3969, 0x396f, 0x397b, 0x3984, 0x398d, 0x3994, 0x399d, 0x39ab, 0x39b9, 0x39c7
    ];

    private static readonly int[] Blocked = [0x3718, 0x3731, 0x374b, 0x3765, 0x377a, 0x378c, 0x3799];

    internal static string Text(int offset) => string.Create(CultureInfo.InvariantCulture, $"#{offset:x}");

    internal static void Write(byte[] file)
    {
        foreach (int offset in Offsets.Concat(Blocked))
        {
            Put(file, offset, Text(offset));
        }

        // DS:2686 is two characters and DS:2689 follows at once, so it cannot hold a marker.
        Put(file, 0x2686, Separator);
        for (int i = 0; i < 4; i++)
        {
            Put(file, RaceNames + 0x10 * i, "race" + i);
            Word(file, 0x283c + 2 * i, RaceNames + 0x10 * i);
            Put(file, ClassNames + 0x10 * i, "role" + i);
            Word(file, 0x2860 + 2 * i, ClassNames + 0x10 * i);
        }

        for (int i = 0; i < Blocked.Length; i++)
        {
            Word(file, BlockedTable + 2 * i, Blocked[i]);
        }

        for (int i = 0; i < 7; i++)
        {
            int offset = AttributeNames + 0x10 * i;
            Put(file, offset, Text(offset));
            Word(file, AttributeTable + 2 * i, offset);
        }
    }

    internal static string AttributeName(int selector) => Text(AttributeNames + 0x10 * selector);

    private static void Put(byte[] file, int offset, string text) =>
        Encoding.ASCII.GetBytes(text + "\0").CopyTo(file.AsSpan(Data + offset));

    private static void Word(byte[] file, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(Data + offset), (ushort)value);
}
