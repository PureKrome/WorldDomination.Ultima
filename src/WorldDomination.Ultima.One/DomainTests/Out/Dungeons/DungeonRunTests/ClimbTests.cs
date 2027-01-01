using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.KeepLevelChangesFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

/// <summary>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </summary>
public sealed class ClimbTests
{
    [Fact]
    public void Climb_GivenTheOptionIsOff_ShouldGenerateTheLevelAgainWithItsFieldsAndSecretDoorsBack()
    {
        // Arrange. Destroy the layout field, find a layout secret door and create a field on open floor.
        var run = Run();
        var field = First(run.Grid, DungeonCell.Field);
        var secret = First(run.Grid, DungeonCell.SecretDoor);
        run.Grid[field.X, field.Y] = DungeonCell.Open;
        run.Grid[secret.X, secret.Y] = DungeonCell.Door;
        run.Grid[1, 3] = DungeonCell.Field;

        // Act.
        DownAndBack(run, keepFirst: false, keepSecond: false);

        // Assert. The DOS rule: every level change generates the level again.
        run.Grid[field.X, field.Y].ShouldBe(DungeonCell.Field);
        run.Grid[secret.X, secret.Y].ShouldBe(DungeonCell.SecretDoor);
        run.Grid[1, 3].ShouldBe(DungeonCell.Open);
    }

    [Fact]
    public void Climb_GivenTheOptionIsOn_ShouldKeepDestroyedFieldsAndFoundSecretDoorsButNotCreatedFields()
    {
        // Arrange.
        var run = Run();
        var field = First(run.Grid, DungeonCell.Field);
        var secret = First(run.Grid, DungeonCell.SecretDoor);
        run.Grid[field.X, field.Y] = DungeonCell.Open;
        run.Grid[secret.X, secret.Y] = DungeonCell.Door;
        run.Grid[1, 3] = DungeonCell.Field;

        // Act.
        DownAndBack(run, keepFirst: true, keepSecond: true);

        // Assert.
        run.Grid[field.X, field.Y].ShouldBe(DungeonCell.Open);
        run.Grid[secret.X, secret.Y].ShouldBe(DungeonCell.Door);
        run.Grid[1, 3].ShouldBe(DungeonCell.Open); // A created field still vanishes, as in DOS.
    }

    [Fact]
    public void Climb_GivenTheOptionIsTurnedOffBeforeTheNextLadder_ShouldDropWhatWasKept()
    {
        // Arrange.
        var run = Run();
        var field = First(run.Grid, DungeonCell.Field);
        run.Grid[field.X, field.Y] = DungeonCell.Open;

        // Act. Kept on the way down, then the option is off for the climb back.
        DownAndBack(run, keepFirst: true, keepSecond: false);

        // Assert.
        run.Grid[field.X, field.Y].ShouldBe(DungeonCell.Field);
    }

    [Fact]
    public void Climb_GivenTheOverworldAbove_ShouldReportTheExitWhateverTheOption()
    {
        // Arrange. Level 1 starts on its ladder up.
        var run = Run();

        // Act.
        var result = run.Climb(keepChanges: true);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Exited);
    }
}
