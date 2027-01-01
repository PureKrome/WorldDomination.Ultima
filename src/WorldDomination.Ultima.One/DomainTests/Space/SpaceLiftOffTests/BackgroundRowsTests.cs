using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceLiftOffTests;

public sealed class BackgroundRowsTests
{
    [Fact]
    public void BackgroundRows_GivenMidCountdown_ShouldKeepEveryOutRowInPlace()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();

        // Act.
        liftOff.Step(() => 0);
        liftOff.Step(() => 0);

        // Assert: the digits are glyph cells on OUT's row 24; nothing scrolled.
        liftOff.BackgroundRows.ShouldBe([0, 1, 2, 3]);
        liftOff.Lines.ShouldBe(["", "", "", "10" + SpaceTexts.CountdownDots + "9" + SpaceTexts.CountdownDots]);
    }

    [Fact]
    public void BackgroundRows_GivenTheBlankLineHasPassed_ShouldScrollOutRowsUpAndClearRowTwentyFour()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();
        liftOff.Step(() => (byte)' ');

        // Act: the closing step prints the blank line, then the lift-off line.
        liftOff.Step(() => 0);

        // Assert: the blank line and the lift-off line each scrolled the window once.
        liftOff.IsComplete.ShouldBeTrue();
        liftOff.BackgroundRows.ShouldBe([2, 3, -1, -1]);
    }

    [Fact]
    public void BackgroundRows_GivenTheFinalStep_ShouldMakeRowTwentyTwoOutRowTwentyFourWithTheCountdown()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();

        // Act.
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => 0);
        }

        // Assert: row 21 is OUT's old row 23, row 22 its old row 24 under the countdown, then the lift-off line, then blank.
        liftOff.BackgroundRows.ShouldBe([2, 3, -1, -1]);
        liftOff.Lines.ShouldBe(["", Countdown, SpaceTexts.LiftedOff, ""]);
    }
}
