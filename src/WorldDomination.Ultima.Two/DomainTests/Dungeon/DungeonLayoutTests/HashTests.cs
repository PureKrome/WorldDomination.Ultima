using static WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLayoutTests.DungeonLayoutFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLayoutTests;

public sealed class HashTests
{
    [Fact]
    public void Hash_GivenEqualWalls_ShouldBeEqualAndNotReadTheTailPastTheMap()
    {
        // Arrange and act.
        var a = DungeonLayout.Hash(File(b => b[10] = 0x80));
        var b = DungeonLayout.Hash(File(x => { x[10] = 0x80; x[DungeonMap.Size + 5] = 9; }));

        // Assert.
        a.ShouldNotBeNull();
        b.ShouldBe(a);
    }

    [Fact]
    public void Hash_GivenAWallCellMoved_ShouldBeDifferent()
    {
        DungeonLayout.Hash(File(b => b[0xf2f] = 0x80)).ShouldNotBe(DungeonLayout.Hash(File()));
    }

    [Theory]
    [InlineData(0x05)] // a monster in an open cell
    [InlineData(0x40)] // a marker on the floor
    [InlineData(0x30)] // ladders
    public void Hash_GivenPlayChangesInAnOpenCell_ShouldNotBePartOfTheLayout(byte value)
    {
        DungeonLayout.Hash(File(b => b[20] = value)).ShouldBe(DungeonLayout.Hash(File()));
    }

    [Fact]
    public void Hash_GivenADoorOrHiddenDoorInAWall_ShouldBePartOfTheLayoutButNotItsMonsterNibble()
    {
        DungeonLayout.Hash(File(b => b[20] = 0xc0)).ShouldNotBe(DungeonLayout.Hash(File(b => b[20] = 0x80)));
        DungeonLayout.Hash(File(b => b[20] = 0xe0)).ShouldNotBe(DungeonLayout.Hash(File(b => b[20] = 0xc0)));
        DungeonLayout.Hash(File(b => b[20] = 0xe3)).ShouldBe(DungeonLayout.Hash(File(b => b[20] = 0xe0)));
    }

    [Fact]
    public void Hash_GivenATruncatedFile_ShouldBeNull() => DungeonLayout.Hash(new byte[DungeonMap.Size - 1]).ShouldBeNull();
}
