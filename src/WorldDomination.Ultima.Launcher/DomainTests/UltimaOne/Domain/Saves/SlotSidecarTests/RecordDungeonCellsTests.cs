using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaOne.Domain.Saves.SlotSidecarTests;

/// <summary>
/// The launcher edits a slot with the sidecar kept (U1-15, #165): the identity (name and seed word) still matches after the edit, unknown sections and
/// quest history survive, and a sidecar of another character is never altered.
/// </summary>
public sealed class RecordDungeonCellsTests
{
    [Fact]
    public void RecordDungeonCells_GivenNewAndRevisitedLevels_ShouldPersistThemWithTheSidecar()
    {
        // Arrange.
        var identity = new SlotIdentity("Avatar", 0x1234);
        var sidecar = SlotSidecar.Create(identity);

        // Act.
        bool first = sidecar.RecordDungeonCells(1, 2, 1, [(0, 0, DungeonMapFeature.Open), (1, 0, DungeonMapFeature.Wall)]);
        bool second = sidecar.RecordDungeonCells(3, 4, 2, [(5, 5, DungeonMapFeature.Door)]);
        bool again = sidecar.RecordDungeonCells(1, 2, 1, [(0, 0, DungeonMapFeature.Open)]);
        var status = SlotSidecar.Parse(sidecar.ToUtf8(), identity, out var parsed);

        // Assert.
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        again.ShouldBeTrue(); // Moved to the end as the most recent.
        status.ShouldBe(SidecarStatus.Usable);
        parsed!.DungeonMaps.Select(map => map.Level).ToList().ShouldBe([2, 1]);
        parsed.DungeonMaps[1].At(1, 0).ShouldBe(DungeonMapFeature.Wall);
    }
}
