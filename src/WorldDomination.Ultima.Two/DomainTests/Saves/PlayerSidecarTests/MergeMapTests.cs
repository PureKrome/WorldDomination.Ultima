namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class MergeMapTests
{
    [Fact]
    public void MergeMap_GivenARememberedMap_ShouldUniteEverythingRememberedAndLeaveTheSourceAlone()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");
        sidecar.MarkMapCellSeen(10, 2, 1, 1);
        sidecar.MarkMapCellSeen(12, 2, 3, 3);
        sidecar.MarkDoorKnown(12, 5, 4, 4);
        sidecar.MarkEastWallSeen(12, 6, 7);

        // Act.
        bool first = sidecar.MergeMap(12, 10);
        bool again = sidecar.MergeMap(12, 10);

        // Assert.
        first.ShouldBeTrue();
        again.ShouldBeFalse();
        sidecar.IsMapCellSeen(10, 2, 1, 1).ShouldBeTrue();
        sidecar.IsMapCellSeen(10, 2, 3, 3).ShouldBeTrue();
        sidecar.IsDoorKnown(10, 5, 4, 4).ShouldBeTrue();
        sidecar.IsEastWallSeen(10, 6, 7).ShouldBeTrue();
        sidecar.IsMapCellSeen(12, 2, 3, 3).ShouldBeTrue();
        sidecar.IsMapCellSeen(12, 2, 1, 1).ShouldBeFalse();
    }

    [Fact]
    public void MergeMap_GivenTheSameMapOrAnOutOfRangeMap_ShouldChangeNothing()
    {
        var sidecar = PlayerSidecar.Create("A");
        sidecar.MarkMapCellSeen(10, 0, 0, 0);
        sidecar.MergeMap(10, 10).ShouldBeFalse();
        sidecar.MergeMap(10, -1).ShouldBeFalse();
        sidecar.MergeMap(256, 10).ShouldBeFalse();
    }
}
