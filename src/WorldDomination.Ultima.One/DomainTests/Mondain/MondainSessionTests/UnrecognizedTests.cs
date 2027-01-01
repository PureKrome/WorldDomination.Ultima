using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</summary>
public sealed class UnrecognizedTests
{
    [Fact]
    public void Unrecognized_GivenAnUnrecognizedKey_ShouldPrintHuhAndTakeATurn()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        var action = encounter.Unrecognized();

        // Assert.
        action.ShouldBe(MondainAction.Unrecognized);
        encounter.Messages[0].ShouldBe("Huh?");
    }
}
