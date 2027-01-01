using static WorldDomination.Ultima.One.DomainTests.Out.OutInventoryTests.OutInventoryGuardFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutInventoryTests;

public sealed class CountTests
{
    [Fact]
    public void Count_GivenAnUnknownKind_ShouldThrow()
    {
        // Arrange.
        // Act.
        var act = () => { _ = OutInventory.Count(Unknown); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
