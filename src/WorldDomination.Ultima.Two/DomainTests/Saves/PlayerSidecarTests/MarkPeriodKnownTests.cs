namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class MarkPeriodKnownTests
{
    [Fact]
    public void MarkPeriodKnown_GivenRepeatedAndOutOfRangeMarks_ShouldReportChangeAndRefuseOutOfRange()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");

        // Act and assert.
        sidecar.MarkPeriodKnown(5).ShouldBeFalse();
        sidecar.MarkPeriodKnown(-1).ShouldBeFalse();
        sidecar.MarkPeriodKnown(4).ShouldBeTrue();
        sidecar.MarkPeriodKnown(4).ShouldBeFalse();
        sidecar.IsPeriodKnown(9).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(0, 64, 0).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(0, 0, -1).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(5, 0, 0).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(0, 5, 5).ShouldBeTrue();
        sidecar.MarkWorldCellSeen(0, 5, 5).ShouldBeFalse();
        sidecar.IsWorldCellSeen(0, 64, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(256, 0, 0, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 16, 0, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 0, 16, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 0, 0, -1).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 0, 3, 3).ShouldBeTrue();
        sidecar.MarkMapCellSeen(0, 0, 3, 3).ShouldBeFalse();
        sidecar.IsMapCellSeen(0, 99, 3, 3).ShouldBeFalse();
    }
}
