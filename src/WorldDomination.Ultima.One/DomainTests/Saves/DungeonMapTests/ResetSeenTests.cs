namespace WorldDomination.Ultima.One.DomainTests.Saves.DungeonMapTests;

/// <summary>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </summary>
public sealed class ResetSeenTests
{
    [Fact]
    public void ResetSeen_GivenANewGrid_ShouldTakeWhatTheNewGridHoldsAndKeepAFoundSecretDoorTheGridKept()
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
}
