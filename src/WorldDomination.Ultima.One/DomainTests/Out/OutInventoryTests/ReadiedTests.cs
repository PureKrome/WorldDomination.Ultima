namespace WorldDomination.Ultima.One.DomainTests.Out.OutInventoryTests;

public sealed class ReadiedTests
{
    [Fact]
    public void Readied_GivenAKindWithoutAReadiedSlot_ShouldThrow()
    {
        // Arrange.
        var inventory = new OutInventory(new byte[820]);

        // Act.
        var act = () => { _ = inventory.Readied(OutItemKind.Gem); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
