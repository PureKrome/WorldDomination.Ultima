namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class MarkMapCellSeenTests
{
    [Fact]
    public void MarkMapCellSeen_GivenCellsOnDifferentMapsAndLevels_ShouldKeepThemPerMapAndLevel()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("AVATAR");
        sidecar.MarkMapCellSeen(21, 0, 1, 2);
        sidecar.MarkMapCellSeen(21, 7, 15, 15);
        PlayerSidecar.Parse(sidecar.ToUtf8(), "AVATAR", out var loaded).ShouldBe(SidecarStatus.Usable);

        // Assert.
        loaded!.IsMapCellSeen(21, 0, 1, 2).ShouldBeTrue();
        loaded.IsMapCellSeen(21, 7, 15, 15).ShouldBeTrue();
        loaded.IsMapCellSeen(21, 1, 1, 2).ShouldBeFalse();
        loaded.IsMapCellSeen(20, 0, 1, 2).ShouldBeFalse();
    }
}
