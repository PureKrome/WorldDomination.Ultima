using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</summary>
public sealed class InformTests
{
    [Fact]
    public void Inform_GivenTheGemIsIntact_ShouldPrintTheCreatingHint()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Inform();

        // Assert.
        encounter.Messages.Take(3).ShouldBe(
            ["Inform and Search...it looks", "as if he is creating the evil", "gem!"]);
    }

    [Fact]
    public void Inform_GivenTheGemIsDestroyed_ShouldPrintTheDiminishedAura()
    {
        // Arrange.
        var encounter = Begin(new(13, 4), new(2, 2), 800);
        encounter.Get();

        // Act.
        encounter.Inform();

        // Assert.
        encounter.Messages.Take(4).ShouldBe(
            [
                "Inform and Search",
                "Mondain's magical aura doth",
                "seem substantially diminished",
                "in the absence of the gem."
            ]);
    }
}
