using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class WorldMapTests
{
    [Fact]
    public void TryCreate_TooShort_ReturnsFalse()
    {
        // Arrange and act.
        bool created = WorldMap.TryCreate(new byte[WorldMap.Size - 1], out var map);

        // Assert.
        created.ShouldBeFalse();
        map.ShouldBeNull();
    }

    [Fact]
    public void TileAt_RowMajor_IsYTimesSixtyFourPlusX()
    {
        // Arrange.
        var bytes = new byte[WorldMap.Size + 0x80];
        bytes[(5 * 64) + 3] = 0x42;
        bytes[WorldMap.Size] = 0x1a;
        WorldMap.TryCreate(bytes, out var map);

        // Act.
        byte tile = map!.TileAt(3, 5);

        // Assert.
        tile.ShouldBe((byte)0x42);
        map.ToBytes().Length.ShouldBe(WorldMap.Size);
    }

    [Fact]
    public void Contains_XAboveSixtyThree_AddressesTheNextRowLikeTheOriginal()
    {
        // Arrange, act and assert: (64, 0) is byte 64, which is cell (0, 1); only offsets past 0xfff are outside.
        WorldMap.Contains(64, 0).ShouldBeTrue();
        WorldMap.Contains(63, 63).ShouldBeTrue();
        WorldMap.Contains(0, 64).ShouldBeFalse();
        WorldMap.Contains(255, 255).ShouldBeFalse();
    }

    [Fact]
    public void SetTile_ThenTileAt_ReadsBackTheStampedValue()
    {
        // Arrange.
        var map = WorldMap.Empty;

        // Act.
        map.SetTile(63, 63, 0xc0);

        // Assert.
        map.TileAt(63, 63).ShouldBe((byte)0xc0);
        map.TileAt(62, 63).ShouldBe((byte)0);
    }

    [Fact]
    public void TileAt_PastTheEnd_Throws()
    {
        // Arrange.
        var map = WorldMap.Empty;

        // Act.
        var exception = Record.Exception(() => map.TileAt(0, 64));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0x00, 0x00)]
    [InlineData(0x08, 0x04)]
    [InlineData(0x14, 0x0a)]
    [InlineData(0xc0, 0x60)]
    [InlineData(0xff, 0x7e)]
    public void ViewValue_Tile_IsShiftedRightOnceAndMaskedToEven(int tile, int expected)
    {
        // Arrange, act and assert.
        WorldMap.ViewValue((byte)tile).ShouldBe((byte)expected);
    }
}
