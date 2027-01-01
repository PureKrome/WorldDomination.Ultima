using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceFlightSessionFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class StatusCellsTests
{
    [Fact]
    public void StatusCells_GivenAFatalDocking_ShouldShowHpAndFoodInTheShieldAndFuelSlots()
    {
        // Arrange. A ship type below 4 cannot dock: 0f25 zeroes HP and food and 62d8/6343 print them in red.
        var departure = Departure(VideoAdapter.Tandy);
        var record = departure.Transfer.Record.Bytes.ToArray();
        SpaceFlightFixture.Word(record, 0x2e, 3);
        var visit = SpaceFlightSessionFixture.Start(new(new(departure.Transfer.Handoff, new PlayerRecord(record))));
        var before = visit.StatusCells;

        // Act.
        FlyToBerth(visit);
        var after = visit.StatusCells;

        // Assert.
        before.Single(c => c is { Column: 36, Row: 21 }).ShouldBe(new(36, 21, " 654", SpaceTextColor.Normal));
        visit.PendingReturn.ShouldNotBeNull();
        visit.FatalReadout.ShouldBe(new(new("   0", true), new("   0", true)));
        after.Single(c => c is { Column: 36, Row: 21 }).ShouldBe(new(36, 21, "   0", SpaceTextColor.Highlight));
        after.Single(c => c is { Column: 36, Row: 22 }).ShouldBe(new(36, 22, "   0", SpaceTextColor.Highlight));
        after.Count(c => c.Row is 21 or 22).ShouldBe(4);
    }

    [Fact]
    public void StatusCells_GivenLabelsAndReadoutsBelowOneHundred_ShouldUseTheRedRole()
    {
        // Arrange.
        var visit = SpaceFurnitureFixture.Start(99, 1000);

        // Act.
        var cells = visit.StatusCells;

        // Assert.
        cells.ShouldBe(
        [
            new(31, 21, SpaceTexts.ShieldLabel, SpaceTextColor.Normal),
            new(31, 22, SpaceTexts.FuelLabel, SpaceTextColor.Normal),
            new(36, 21, "1000", SpaceTextColor.Normal),
            new(36, 22, "  99", SpaceTextColor.Highlight)
        ]);
    }
}
