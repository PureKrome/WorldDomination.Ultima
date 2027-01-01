namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonLevelTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenTheObservedDosEntrySeed_ShouldMatchAdjacentTerrain()
    {
        // Arrange. Only the observed inputs and terrain results come from the DOS run.
        // Act. Dungeon 49 is at (48,11) in the DS:18c8/191c table.
        var layout = new DungeonLevel(
            (48, 11),
            0,
            1,
            0x8dc);

        // Assert.
        layout[1, 1].ShouldBe(DungeonCell.LadderUp);
        layout[1, 2].ShouldBe(DungeonCell.Open);
        layout[2, 1].ShouldBe(DungeonCell.Door);
        layout[0, 1].ShouldBe(DungeonCell.Wall);
        layout[1, 0].ShouldBe(DungeonCell.Wall);
    }

    [Theory]
    [InlineData(1, "11111111111 17008000001 12332321221 10000006001 13312322331 10000000001 13213113121 10000000001 13323331321 10000000001 11111111111")]
    [InlineData(2, "11111111111 10000000001 11321213131 10000007001 11323111221 10000000001 11121212121 10060000001 11332223211 10000080001 11111111111")]
    [InlineData(10, "11111111111 10000000101 13223833231 10100007101 11221123231 10000000001 13213221121 10000000001 11312113111 10100080001 11111111111")]
    public void Constructor_GivenTheRecordSeedAndDosBlockTables_ShouldMatchColumnMajorTerrain(int floor, string columns)
    {
        // Arrange.
        byte[] expected = columns.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Select(code => (byte)(code - '0')).ToArray();

        // Act.
        var layout = new DungeonLevel(
            (0, 1),
            PlayerRecordFixture.Seed,
            floor,
            0x8dc);
        byte[] terrain = new byte[121];
        byte[] items = new byte[121];
        for (int i = 0; i < 121; i++)
        {
            terrain[i] = (byte)layout[i / 11, i % 11];
            items[i] = (byte)layout.ItemAt(i / 11, i % 11);
        }

        // Assert.
        terrain.ShouldBe(expected);
        if (floor == 1)
        {
            items[14].ShouldBe((byte)5);
            items[104].ShouldBe((byte)5);
            items.Count(item => item != 0).ShouldBe(2);
        }
    }
}
