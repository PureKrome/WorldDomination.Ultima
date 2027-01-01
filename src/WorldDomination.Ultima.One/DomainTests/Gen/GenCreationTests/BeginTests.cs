using static WorldDomination.Ultima.One.DomainTests.Gen.GenCreationTests.GenCreationFixture;

namespace WorldDomination.Ultima.One.DomainTests.Gen.GenCreationTests;

public sealed class BeginTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Begin_GivenASlotOutsideTheDosRoster_ShouldRejectTheSlot(int slot)
    {
        // Arrange.
        var creation = new GenCreation(new FixedClock(FixtureUtc));

        // Act.
        var exception = Record.Exception(() => creation.Begin(slot));
        var step = creation.Step;
        bool keyAccepted = creation.PressKey(' ');

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("slot");
        step.ShouldBe(GenCreationStep.NotStarted);
        keyAccepted.ShouldBeFalse();
    }
}
