namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class MarkAllWorldCellsSeenTests
{
    [Fact]
    public void MarkAllWorldCellsSeen_GivenAnEra_ShouldMarkEveryCellOfThatEraOnlyAndSurviveTheFile()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("AVATAR");

        // Act.
        bool first = sidecar.MarkAllWorldCellsSeen(1);
        bool again = sidecar.MarkAllWorldCellsSeen(1);
        PlayerSidecar.Parse(sidecar.ToUtf8(), "AVATAR", out var loaded).ShouldBe(SidecarStatus.Usable);

        // Assert.
        first.ShouldBeTrue();
        again.ShouldBeFalse();
        loaded!.IsWorldCellSeen(1, 0, 0).ShouldBeTrue();
        loaded.IsWorldCellSeen(1, 63, 63).ShouldBeTrue();
        loaded.IsWorldCellSeen(0, 5, 5).ShouldBeFalse();
        Enumerable.Range(0, 4096).ShouldAllBe(i => loaded.IsWorldCellSeen(1, i % 64, i / 64));
    }

    [Fact]
    public void MarkAllWorldCellsSeen_GivenSomeCellsWereSeen_ShouldChangeTheRest()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("AVATAR");
        sidecar.MarkWorldCellSeen(0, 3, 3);

        // Act and assert.
        sidecar.MarkAllWorldCellsSeen(0).ShouldBeTrue();
        sidecar.IsWorldCellSeen(0, 40, 40).ShouldBeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void MarkAllWorldCellsSeen_GivenAnEraOutsideTheFive_ShouldChangeNothing(int era)
    {
        PlayerSidecar.Create("AVATAR").MarkAllWorldCellsSeen(era).ShouldBeFalse();
    }
}
