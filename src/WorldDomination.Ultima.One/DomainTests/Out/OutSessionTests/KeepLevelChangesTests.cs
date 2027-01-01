namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class KeepLevelChangesTests : OutSessionTestsBase
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeepLevelChanges_GivenAFoundSecretDoorAcrossALadder_ShouldFollowTheOption(bool keep)
    {
        var expected = keep ? DungeonCell.Door : DungeonCell.SecretDoor;

        // Arrange. A secret door of the layout counted as found, then down a ladder and back up.
        var (session, _, _) = StartInDungeon();
        session.KeepLevelChanges = keep;
        var run = session.ActiveDungeon.ShouldNotBeNull();
        var secret = Enumerable.Range(1, 9).SelectMany(x => Enumerable.Range(1, 9).Select(y => (X: x, Y: y)))
            .First(cell => run.Grid[cell.X, cell.Y] == DungeonCell.SecretDoor);
        run.Grid[secret.X, secret.Y] = DungeonCell.Door;
        run.Grid[1, 1] = DungeonCell.LadderDown;

        // Act.
        var down = session.NavigateDungeon(DungeonCommand.Climb);
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderUp;
        var up = session.NavigateDungeon(DungeonCommand.Climb);

        // Assert.
        down.ShouldBe(DungeonCommandResult.Descended);
        up.ShouldBe(DungeonCommandResult.Ascended);
        run.Grid[secret.X, secret.Y].ShouldBe(expected);
    }
}
