namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class FreeTurningSessionExtensions
{
    // The monsters' cells on the active level, read straight from the grid.
    internal static List<(int X, int Y)> DungeonMonstersForTest(this OutSession session)
    {
        var run = session.ActiveDungeon.ShouldNotBeNull();
        List<(int X, int Y)> cells = [];
        for (int x = 0; x <= DungeonLevel.Border; x++)
        {
            for (int y = 0; y <= DungeonLevel.Border; y++)
            {
                if (run.Grid.MonsterAt((x, y)) != DungeonLevel.Empty)
                {
                    cells.Add((x, y));
                }
            }
        }

        return cells;
    }
}
