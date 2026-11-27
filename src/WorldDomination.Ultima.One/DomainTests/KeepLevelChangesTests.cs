using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </summary>
public sealed class KeepLevelChangesTests
{
    // Character seed 3 at the entrance (48, 11): level 1 has a force field at (1, 4), in view from the entry ladder facing south.
    private const ushort FieldSeed = 3;
    private static readonly (int X, int Y) Entrance = (48, 11);

    private static DungeonRun Run() => new(Entrance, FieldSeed, DungeonDataFixture.Clock);

    private static (int X, int Y) First(DungeonLevel grid, DungeonCell cell)
    {
        for (int x = 1; x < DungeonLevel.Border; x++)
        {
            for (int y = 1; y < DungeonLevel.Border; y++)
            {
                if (grid[x, y] == cell)
                {
                    return (x, y);
                }
            }
        }

        throw new InvalidOperationException($"No {cell} on the level.");
    }

    // Down the ladder planted under the player, then up a ladder planted on the level below, back to level 1 generated again.
    private static void DownAndBack(DungeonRun run, bool keepFirst, bool keepSecond)
    {
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderDown;
        run.Climb(keepFirst).ShouldBe(DungeonCommandResult.Descended);
        run.Level.ShouldBe(2);
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderUp;
        run.Climb(keepSecond).ShouldBe(DungeonCommandResult.Ascended);
        run.Level.ShouldBe(1);
    }

    [Fact]
    public void Climb_OptionOff_GeneratesTheLevelAgainWithItsFieldsAndSecretDoorsBack()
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
    public void Climb_OptionOn_KeepsDestroyedFieldsAndFoundSecretDoorsButNotCreatedFields()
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
    public void Climb_OptionTurnedOffBeforeTheNextLadder_DropsWhatWasKept()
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
    public void ANewVisit_StartsFromTheLayoutWhateverWasKeptBefore()
    {
        // Arrange. A visit that kept a destroyed field across ladders.
        var first = Run();
        var field = First(first.Grid, DungeonCell.Field);
        first.Grid[field.X, field.Y] = DungeonCell.Open;
        DownAndBack(first, keepFirst: true, keepSecond: true);

        // Act. Leaving the dungeon ends the run; entering again starts a new one.
        var second = Run();

        // Assert.
        first.Grid[field.X, field.Y].ShouldBe(DungeonCell.Open);
        second.Grid[field.X, field.Y].ShouldBe(DungeonCell.Field);
    }

    [Fact]
    public void Climb_ToTheOverworld_ReportsTheExitWhateverTheOption()
    {
        // Arrange. Level 1 starts on its ladder up.
        var run = Run();

        // Act.
        var result = run.Climb(keepChanges: true);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Exited);
    }

    [Fact]
    public void Map_FieldSeenThenDestroyed_ShowsTheFieldThenOpenFloor()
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

    [Fact]
    public void ResetSeen_TakesWhatTheNewGridHoldsAndKeepsAFoundSecretDoorTheGridKept()
    {
        // Arrange.
        var map = new DungeonMap(48, 11, 1);
        map.Set(1, 1, DungeonMapFeature.Open); // A field destroyed before: the new grid has it back.
        map.Set(2, 1, DungeonMapFeature.ForceField); // A field created before: gone.
        map.Set(3, 1, DungeonMapFeature.FoundSecretDoor); // Found before: hidden again.
        map.Set(4, 1, DungeonMapFeature.SecretDoor); // The grid kept it found (the option).
        map.Set(5, 1, DungeonMapFeature.Door); // An ordinary door.
        var now = new Dictionary<(int, int), DungeonMapFeature>
        {
            [(1, 1)] = DungeonMapFeature.ForceField,
            [(2, 1)] = DungeonMapFeature.Open,
            [(3, 1)] = DungeonMapFeature.SecretDoor,
            [(4, 1)] = DungeonMapFeature.Door,
            [(5, 1)] = DungeonMapFeature.Door
        };

        // Act.
        bool changed = map.ResetSeen((x, y) => now.TryGetValue((x, y), out var feature) ? feature : DungeonMapFeature.Wall);
        bool again = map.ResetSeen((x, y) => now.TryGetValue((x, y), out var feature) ? feature : DungeonMapFeature.Wall);

        // Assert.
        changed.ShouldBeTrue();
        again.ShouldBeFalse();
        map.At(1, 1).ShouldBe(DungeonMapFeature.ForceField);
        map.At(2, 1).ShouldBe(DungeonMapFeature.Open);
        map.At(3, 1).ShouldBe(DungeonMapFeature.SecretDoor);
        map.At(4, 1).ShouldBe(DungeonMapFeature.FoundSecretDoor);
        map.At(5, 1).ShouldBe(DungeonMapFeature.Door);
        map.At(6, 1).ShouldBe(DungeonMapFeature.Unseen); // Never seen: untouched.
    }

    [Fact]
    public void ResetLevel_AnUnknownLevel_ChangesNothing()
    {
        // Arrange.
        var book = new DungeonMapBook();

        // Act.
        bool changed = book.ResetLevel(48, 11, 3, (_, _) => DungeonMapFeature.Wall);

        // Assert.
        changed.ShouldBeFalse();
        book.Maps.ShouldBeEmpty();
    }

    [Fact]
    public void ToUtf8_Parse_ForceFieldsRoundTripAsLowerF()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        var sidecar = SlotSidecar.Create(identity);
        _ = sidecar.RecordDungeonCells(48, 11, 2, [(2, 1, DungeonMapFeature.ForceField)]);

        // Act.
        byte[] bytes = sidecar.ToUtf8();
        _ = SlotSidecar.Parse(bytes, identity, out var reloaded);

        // Assert.
        System.Text.Encoding.UTF8.GetString(bytes).ShouldContain("??f");
        reloaded!.DungeonMaps.ShouldHaveSingleItem().At(2, 1).ShouldBe(DungeonMapFeature.ForceField);
    }

    [Fact]
    public void ResetDungeonLevel_ThroughTheSidecar_ResetsThatLevel()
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
