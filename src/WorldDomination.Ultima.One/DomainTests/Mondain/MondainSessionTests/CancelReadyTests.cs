using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</summary>
public sealed class CancelReadyTests
{
    [Fact]
    public void CancelReady_GivenTheReadyIsCancelled_ShouldPrintReadyNothing()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.CancelReady();

        // Assert.
        encounter.Messages[0].ShouldBe("Ready nothing");
    }
}
