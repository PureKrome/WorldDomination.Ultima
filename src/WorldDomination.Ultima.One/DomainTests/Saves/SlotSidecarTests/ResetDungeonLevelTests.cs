namespace WorldDomination.Ultima.One.DomainTests.Saves.SlotSidecarTests;

/// <summary>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </summary>
public sealed class ResetDungeonLevelTests
{
    [Fact]
    public void ResetDungeonLevel_GivenTheSidecar_ShouldResetThatLevel()
    {
        // Arrange.
        var sidecar = SlotSidecar.Create(new SlotIdentity("QA Walker", 7));
        _ = sidecar.RecordDungeonCells(48, 11, 1, [(2, 1, DungeonMapFeature.ForceField)]);

        // Act.
        bool changed = sidecar.ResetDungeonLevel(48, 11, 1, (_, _) => DungeonMapFeature.Open);

        // Assert.
        changed.ShouldBeTrue();
        sidecar.DungeonMaps.ShouldHaveSingleItem().At(2, 1).ShouldBe(DungeonMapFeature.Open);
    }
}
