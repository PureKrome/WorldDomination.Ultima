using System.Collections.Immutable;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

internal static class SpaceStatsFixture
{
    internal static readonly ImmutableArray<SpaceTextCell> Header =
    [
        new(14, 0, SpaceTexts.Inventory, SpaceTextColor.Normal)
    ];

    // 6586/656b: the name, dots out to thirteen columns, then the number in four columns with dot leaders.
    internal static string Entry(string name, int value) =>
        name.PadRight(13, '.') + value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4, '.');

    internal static SpaceFlightSession Start(byte[] record, VideoAdapter adapter = VideoAdapter.Cga) =>
        SpaceFlightSession.Start(
            new(new(new(adapter, 4), new PlayerRecord(record))),
            () => SpaceFlightFixture.Assets(adapter),
            out _).ShouldNotBeNull();

    internal static byte[] Record()
    {
        var bytes = new byte[PlayerRecord.Size];
        Word(bytes, 0x34, 39);
        Word(bytes, 0x36, 39);
        Word(bytes, 0xb0, 321);
        Word(bytes, 0xb2, 654);
        return bytes;
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        SpaceFlightFixture.Word(bytes, offset, unchecked((short)value));

    internal static void Text(byte[] bytes, int offset, string text) =>
        Encoding.ASCII.GetBytes(text, bytes.AsSpan(offset));
}
