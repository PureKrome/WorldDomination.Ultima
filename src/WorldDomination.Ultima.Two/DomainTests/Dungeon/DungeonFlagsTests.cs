using WorldDomination.Ultima.Two.Domain.Dungeon;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

public sealed class DungeonFlagsTests
{
    [Fact]
    public void Read_FacingSouth_ReadsTheOwnAheadAndBehindCells()
    {
        // Arrange.
        var map = DungeonMap.Empty;
        map.SetCell(1, 5, 5, 0x31);
        map.SetCell(1, 5, 6, 0x82);
        map.SetCell(1, 5, 4, 0x13);
        var view = new DungeonViewpoint(1, 5, 5, 0, 1);

        // Act.
        var flags = DungeonFlags.Read(map, view);

        // Assert.
        flags.Here.ShouldBe((byte)0x31);
        flags.Ahead.ShouldBe((byte)0x82);
        flags.Behind.ShouldBe((byte)0x13);
    }

    [Theory]
    [InlineData(0x00, false)]
    [InlineData(0x80, true)]
    [InlineData(0xc0, false)]
    [InlineData(0x01, true)]
    [InlineData(0x10, false)]
    public void ForwardBlocked_Ahead_IsAMonsterNibbleOrExactlyTheWall(int ahead, bool blocked)
    {
        // Arrange.
        var flags = new DungeonFlags(0, (byte)ahead, 0);

        // Act.
        bool result = flags.ForwardBlocked;

        // Assert.
        result.ShouldBe(blocked);
    }

    [Theory]
    [InlineData(0x00, false)]
    [InlineData(0x80, true)]
    [InlineData(0xc0, true)]
    [InlineData(0x08, true)]
    [InlineData(0x70, false)]
    public void BackwardBlocked_Behind_IsBit7OrAMonsterNibble(int behind, bool blocked)
    {
        // Arrange.
        var flags = new DungeonFlags(0, 0, (byte)behind);

        // Act.
        bool result = flags.BackwardBlocked;

        // Assert.
        result.ShouldBe(blocked);
    }

    [Fact]
    public void Ladders_Here_AreBits4And5()
    {
        // Arrange.
        var flags = new DungeonFlags(0x30, 0, 0);

        // Act and assert.
        flags.HereHasLadderUp.ShouldBeTrue();
        flags.HereHasLadderDown.ShouldBeTrue();
        new DungeonFlags(0x40, 0, 0).HereHasLadderUp.ShouldBeFalse();
    }
}
