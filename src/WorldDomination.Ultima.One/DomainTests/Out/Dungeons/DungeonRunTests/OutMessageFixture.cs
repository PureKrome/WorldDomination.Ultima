namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

internal static class OutMessageFixture
{
    internal static DungeonRun CreateRun(DungeonRandom random) => new(
        (0, 1),
        PlayerRecordFixture.Seed,
        DungeonDataFixture.Clock,
        random);

    internal static OutRecord RecordWithStats()
    {
        var bytes = PlayerRecordFixture.Create();
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x12), 0);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x18), 30);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x1a), 50);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x22), 30);
        return new OutRecord(new Domain.Saves.PlayerRecord(bytes), "synthetic");
    }
}
