namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

internal static class KeepLevelChangesFixture
{
    // Character seed 3 at the entrance (48, 11): level 1 has a force field at (1, 4), in view from the entry ladder facing south.
    internal const ushort FieldSeed = 3;

    internal static readonly (int X, int Y) Entrance = (48, 11);

    internal static DungeonRun Run() => new(Entrance, FieldSeed, DungeonDataFixture.Clock);

    internal static (int X, int Y) First(DungeonLevel grid, DungeonCell cell)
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
    internal static void DownAndBack(DungeonRun run, bool keepFirst, bool keepSecond)
    {
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderDown;
        run.Climb(keepFirst).ShouldBe(DungeonCommandResult.Descended);
        run.Level.ShouldBe(2);
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderUp;
        run.Climb(keepSecond).ShouldBe(DungeonCommandResult.Ascended);
        run.Level.ShouldBe(1);
    }
}
