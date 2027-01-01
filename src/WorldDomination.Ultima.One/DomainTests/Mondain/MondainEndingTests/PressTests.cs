using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests.MondainScreenFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests;

/// <summary>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</summary>
public sealed class PressTests
{
    [Fact]
    public void Press_GivenAKeyDuringTheWindow_ShouldEndThePreludeAtOnce()
    {
        // Arrange.
        var encounter = Start(new(13, 4), new(2, 2), health: 100, bossHealth: 0);
        encounter.Get();
        var ending = encounter.Ending.ShouldNotBeNull();

        // Act. A key during the sounds is flushed (1f12); one at tick 80 is inside the busy poll window (76 to 95).
        bool duringSounds = ending.Press(40);
        bool accepted = ending.Press(80);

        // Assert.
        duringSounds.ShouldBeFalse();
        accepted.ShouldBeTrue();
        ending.Phase.ShouldBe(MondainEndingPhase.Image);
    }
}
