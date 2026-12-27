using WorldDomination.Ultima.Two.Domain.Dungeon;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

// U2-H3 (#304): which eras share one tower or dungeon.
public sealed class DungeonLayoutTests
{
    private static byte[] File(Action<byte[]>? edit = null)
    {
        var bytes = new byte[DungeonMap.Size + 0x80];
        edit?.Invoke(bytes);
        return bytes;
    }

    [Fact]
    public void Hash_EqualWalls_AreEqual_AndTheTailPastTheMapIsNotRead()
    {
        // Arrange and act.
        var a = DungeonLayout.Hash(File(b => b[10] = 0x80));
        var b = DungeonLayout.Hash(File(x => { x[10] = 0x80; x[DungeonMap.Size + 5] = 9; }));

        // Assert.
        a.ShouldNotBeNull();
        b.ShouldBe(a);
    }

    [Fact]
    public void Hash_AWallCellMoved_IsDifferent()
    {
        DungeonLayout.Hash(File(b => b[0xf2f] = 0x80)).ShouldNotBe(DungeonLayout.Hash(File()));
    }

    [Theory]
    [InlineData(0x05)] // a monster in an open cell
    [InlineData(0x40)] // a marker on the floor
    [InlineData(0x30)] // ladders
    public void Hash_WhatPlayChangesInAnOpenCell_IsNotPartOfTheLayout(byte value)
    {
        DungeonLayout.Hash(File(b => b[20] = value)).ShouldBe(DungeonLayout.Hash(File()));
    }

    [Fact]
    public void Hash_ADoorOrHiddenDoorInAWall_IsPartOfTheLayout_ButItsMonsterNibbleIsNot()
    {
        DungeonLayout.Hash(File(b => b[20] = 0xc0)).ShouldNotBe(DungeonLayout.Hash(File(b => b[20] = 0x80)));
        DungeonLayout.Hash(File(b => b[20] = 0xe0)).ShouldNotBe(DungeonLayout.Hash(File(b => b[20] = 0xc0)));
        DungeonLayout.Hash(File(b => b[20] = 0xe3)).ShouldBe(DungeonLayout.Hash(File(b => b[20] = 0xe0)));
    }

    [Fact]
    public void Hash_ATruncatedFile_IsNull() => DungeonLayout.Hash(new byte[DungeonMap.Size - 1]).ShouldBeNull();

    [Fact]
    public void CanonicalEra_EqualLayouts_ShareTheLowestEra_AndOthersStayApart()
    {
        // Arrange: eras 1, 2 and 4 equal; era 3 different; era 0 unreadable.
        string?[] hashes = [null, "a", "a", "b", "a"];

        // Act and assert.
        DungeonLayout.CanonicalEra(hashes, 1).ShouldBe(1);
        DungeonLayout.CanonicalEra(hashes, 2).ShouldBe(1);
        DungeonLayout.CanonicalEra(hashes, 4).ShouldBe(1);
        DungeonLayout.CanonicalEra(hashes, 3).ShouldBe(3);
        DungeonLayout.CanonicalEra(hashes, 0).ShouldBe(0);
    }

    [Fact]
    public void CanonicalEra_ShareAll_UsesTheLowestReadableEra_WhateverTheHashes()
    {
        // Arrange: era 0 unreadable, eras 1 and 3 differ from the rest.
        string?[] hashes = [null, "b", "a", "c", "a"];

        // Act and assert.
        DungeonLayout.CanonicalEra(hashes, 1, shareAll: true).ShouldBe(1);
        DungeonLayout.CanonicalEra(hashes, 2, shareAll: true).ShouldBe(1);
        DungeonLayout.CanonicalEra(hashes, 3, shareAll: true).ShouldBe(1);
        DungeonLayout.CanonicalEra(hashes, 4, shareAll: true).ShouldBe(1);
        DungeonLayout.CanonicalEra(hashes, 0, shareAll: true).ShouldBe(0);
    }

    [Fact]
    public void CanonicalEra_AnEraOutsideTheList_StandsAlone() => DungeonLayout.CanonicalEra(["a"], 7).ShouldBe(7);

    [Fact]
    public void CanonicalEra_NullList_Throws() => Should.Throw<ArgumentNullException>(() => DungeonLayout.CanonicalEra(null!, 0));
}
