namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

internal static class SpaceSessionFixture
{
    internal static SpaceHitBox Target => new(3, 5, 21, 17);

    internal static byte[] Player(short fuel, short shields)
    {
        var bytes = new byte[PlayerRecord.Size];
        Array.Fill(bytes, (byte)0x5a);
        Word(bytes, 0x26, 6000);
        Word(bytes, 0xa6, 19);
        Word(bytes, 0xb0, fuel);
        Word(bytes, 0xb2, shields);
        return bytes;
    }

    internal static OutSpaceDeparture Departure(byte[] bytes) =>
        new(new OutTransfer(new OutHandoff(VideoAdapter.Tandy, 4), new PlayerRecord(bytes)));

    internal static void AssertReturn(
        SpaceSession session,
        OutSpaceDeparture departure,
        byte[] expected)
    {
        var returned = session.PendingReturn.ShouldNotBeNull();
        returned.Handoff.ShouldBe(departure.Transfer.Handoff);
        returned.Record.Bytes.ToArray().ShouldBe(expected);
    }

    internal static void ZeroVitals(byte[] record)
    {
        Word(record, 0x16, 0);
        Word(record, 0x28, 0);
    }

    internal static void Word(byte[] bytes, int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), value);
}
