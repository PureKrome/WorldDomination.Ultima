namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLayoutTests;

public sealed class CanonicalEraTests
{
    [Fact]
    public void CanonicalEra_GivenEqualLayouts_ShouldShareTheLowestEraAndKeepOthersApart()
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
    public void CanonicalEra_GivenShareAll_ShouldUseTheLowestReadableEraWhateverTheHashes()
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
    public void CanonicalEra_GivenAnEraOutsideTheList_ShouldStandAlone() => DungeonLayout.CanonicalEra(["a"], 7).ShouldBe(7);

    [Fact]
    public void CanonicalEra_GivenANullList_ShouldThrow() => Should.Throw<ArgumentNullException>(() => DungeonLayout.CanonicalEra(null!, 0));
}
