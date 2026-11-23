using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

/// <summary>
/// Synthetic strings for the OUT.EXE pointer tables the port still reads (blocked messages, attributes, races, classes
/// and princesses). A blocked message is its own offset after a hash sign, for example "#3718". No game text is used.
/// </summary>
internal static class OutMessageFixture
{
    private const int Data = 0xd680, BlockedTable = 0x37ae, AttributeTable = 0x28aa, AttributeNames = 0x3500;
    private const int RaceNames = 0x3580, ClassNames = 0x35c0;
    private const int PrincessTable = 0x31cc, PrincessNames = 0x3880;

    private static readonly int[] Blocked = [0x3718, 0x3731, 0x374b, 0x3765, 0x377a, 0x378c, 0x3799];

    private static readonly int[] Starts = [.. Blocked.Order()];

    internal static string Text(int offset)
    {
        string full = string.Create(CultureInfo.InvariantCulture, $"#{offset:x}");
        int next = Starts.FirstOrDefault(start => start > offset);
        return next == 0 ? full : full[..Math.Max(1, Math.Min(full.Length, next - offset - 1))];
    }

    internal static void Write(byte[] file)
    {
        foreach (int offset in Blocked)
        {
            Put(file, offset, Text(offset));
        }

        for (int i = 0; i < 4; i++)
        {
            Put(file, RaceNames + 0x10 * i, "race" + i);
            Word(file, 0x283c + 2 * i, RaceNames + 0x10 * i);
            Put(file, ClassNames + 0x10 * i, "role" + i);
            Word(file, 0x2860 + 2 * i, ClassNames + 0x10 * i);
        }

        for (int i = 0; i < 8; i++)
        {
            Put(file, PrincessNames + 0x10 * i, "princess" + i);
            Word(file, PrincessTable + 2 * i, PrincessNames + 0x10 * i);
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

    /// <summary>The synthetic name the fixture gives to a princess of the DS:31cc table.</summary>
    internal static string PrincessName(int castle) => "princess" + castle;

    /// <summary>Writes a text at a data segment offset, for tests that need their own strings.</summary>
    private static void Put(byte[] file, int offset, string text) =>
        Encoding.ASCII.GetBytes(text + "\0").CopyTo(file.AsSpan(Data + offset));

    private static void Word(byte[] file, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(Data + offset), (ushort)value);
}
