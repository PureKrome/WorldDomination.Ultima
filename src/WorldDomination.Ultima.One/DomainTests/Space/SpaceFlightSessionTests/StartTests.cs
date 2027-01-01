using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class StartTests
{
    [Fact]
    public void Start_GivenNoShields_ShouldBuildTheCockpitWithHpAndFoodThenReturn()
    {
        // Arrange. 3bde-3bf6: redraw_view, show_fuel, show_shields, then fatal_return prints HP and food.
        var departure = SpaceFlightSessionFixture.Departure(VideoAdapter.Ega, shields: 0);

        // Act.
        var visit = SpaceFlightSession.Start(departure, () => SpaceFlightFixture.Assets(VideoAdapter.Ega), out var returned);

        // Assert.
        var transfer = returned.ShouldNotBeNull();
        visit.PendingReturn.ShouldBeSameAs(transfer);
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[0x16..]).ShouldBe((short)0);
        visit.FatalReadout.ShouldBe(new(new("   0", true), new("   0", true)));
        visit.StatusCells.Single(c => c is { Column: 36, Row: 22 }).Color.ShouldBe(SpaceTextColor.Highlight);
    }

    [Fact]
    public void Start_GivenAfterLiftOff_ShouldKeepTheCountdownInTheMessageLog()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => 0);
        }

        // Act.
        var visit = SpaceMessageFixture.Start(SpaceMessageFixture.Departure(), liftOff);

        // Assert.
        visit.MessageLines.ShouldBe(["", Countdown, SpaceTexts.LiftedOff, ""]);
    }
}
