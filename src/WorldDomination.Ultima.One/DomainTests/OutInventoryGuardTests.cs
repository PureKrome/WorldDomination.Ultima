using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutInventoryGuardTests
{
    private const OutItemKind Unknown = (OutItemKind)99;

    [Fact]
    public void Count_UnknownKind_Throws()
    {
        // Arrange.
        // Act.
        var act = () => { _ = OutInventory.Count(Unknown); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Readied_KindWithoutReadiedSlot_Throws()
    {
        // Arrange.
        var inventory = new OutInventory(new byte[820]);

        // Act.
        var act = () => { _ = inventory.Readied(OutItemKind.Gem); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
