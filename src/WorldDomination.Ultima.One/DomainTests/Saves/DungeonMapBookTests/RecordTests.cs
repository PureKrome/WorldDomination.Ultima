using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.KeepLevelChangesFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutSessionTestsBase;

namespace WorldDomination.Ultima.One.DomainTests.Saves.DungeonMapBookTests;

/// <summary>
/// <para>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</para>
/// <para>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </para>
/// </summary>
public sealed class RecordTests
{
    [Fact]
    public void Record_GivenASecretDoor_ShouldHideItUntilFoundAndHideItAgainWhenTheLevelHidesIt()
    {
        // Arrange. The level is generated again on every visit, so the secret door is hidden again the second time.
        var book = new DungeonMapBook();
        var run = OpenRun();
        run.Grid[2, 1] = DungeonCell.SecretDoor;
        run.Turn((1, 0));
        _ = book.Record(48, 11, 1, DungeonSight.Seen(run));
        var before = book.Maps[0].At(2, 1);

        // Act.
        bool found = run.Search();
        _ = book.Record(48, 11, 1, DungeonSight.Seen(run));
        var after = book.Maps[0].At(2, 1);
        var second = OpenRun();
        second.Grid[2, 1] = DungeonCell.SecretDoor;
        second.Turn((1, 0));
        _ = book.Record(48, 11, 1, DungeonSight.Seen(second));

        // Assert.
        found.ShouldBeTrue();
        before.ShouldBe(DungeonMapFeature.SecretDoor);
        after.ShouldBe(DungeonMapFeature.FoundSecretDoor);
        book.Maps[0].At(2, 1).ShouldBe(DungeonMapFeature.SecretDoor); // The next visit hides it again (#183).
    }

    [Fact]
    public void Record_GivenMapsFromBeforeSecretDoorsWereStored_ShouldUpgradeOnTheNextSighting()
    {
        // Arrange. An older map held a found secret door as a door and an unfound one as a wall.
        var map = new DungeonMapBook();
        _ = map.Record(48, 11, 1, [(2, 1, DungeonMapFeature.Door), (3, 1, DungeonMapFeature.Wall)]);

        // Act. The level is generated again, so both are hidden secret doors when seen now.
        _ = map.Record(48, 11, 1, [(2, 1, DungeonMapFeature.SecretDoor), (3, 1, DungeonMapFeature.SecretDoor)]);

        // Assert. Both are hidden: the old door was found on an earlier visit, and the game hid it again (#183).
        map.Maps[0].At(2, 1).ShouldBe(DungeonMapFeature.SecretDoor);
        map.Maps[0].At(3, 1).ShouldBe(DungeonMapFeature.SecretDoor);
    }

    [Fact]
    public void Record_GivenASecondLevel_ShouldBeKeptApartAndTheLatestMoveToTheEnd()
    {
        // Arrange.
        var book = new DungeonMapBook();
        var run = OpenRun();

        // Act.
        bool first = book.Record(48, 11, 1, DungeonSight.Seen(run));
        bool second = book.Record(48, 11, 2, DungeonSight.Seen(run));
        bool other = book.Record(10, 20, 1, DungeonSight.Seen(run));
        bool revisit = book.Record(48, 11, 1, DungeonSight.Seen(run));
        bool repeat = book.Record(48, 11, 1, DungeonSight.Seen(run));

        // Assert.
        (first, second, other, revisit, repeat).ShouldBe((true, true, true, true, false));
        book.Maps.Select(map => (map.EntranceX, map.EntranceY, map.Level)).ShouldBe([(48, 11, 2), (10, 20, 1), (48, 11, 1)]);
    }

    [Fact]
    public void Record_GivenAFieldSeenThenDestroyed_ShouldShowTheFieldThenOpenFloor()
    {
        // Arrange.
        var book = new DungeonMapBook();
        var run = Run();
        _ = book.Record(Entrance.X, Entrance.Y, 1, DungeonSight.Seen(run));
        var before = book.Maps[0].At(1, 4);

        // Act. The Destroy spell clears the field ahead.
        run.Grid[1, 4] = DungeonCell.Open;
        _ = book.Record(Entrance.X, Entrance.Y, 1, DungeonSight.Seen(run));

        // Assert.
        before.ShouldBe(DungeonMapFeature.ForceField);
        book.Maps[0].At(1, 4).ShouldBe(DungeonMapFeature.Open);
    }
}
