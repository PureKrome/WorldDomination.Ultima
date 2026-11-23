using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

/// <summary>Synthetic OUT map assets and fixed clocks. No bytes are taken from a game installation.</summary>
internal static class DungeonDataFixture
{
    internal static byte[] ReadAsset(string file) => file switch
    {
        "MAP.BIN" => OverworldDataFixture.CreateMap(),
        "EGATILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
        _ => throw new FileNotFoundException(file)
    };

    /// <summary>A synthetic player record standing on dungeon 49, which the DS:18c8/191c table puts at (48,11).</summary>
    internal static byte[] Player() => InteriorDataFixture.Player(49);

    /// <summary>
    /// Empties the generated floor of monsters, then opens the cell south of the entry (1,2), the one the player faces,
    /// and puts a monster of the given type and hits there.
    /// </summary>
    internal static DungeonRun MonsterAhead(OutSession session, int type, int hits)
    {
        var run = ClearMonsters(session);
        run.Grid[1, 2] = DungeonCell.Open;
        run.Grid.SetMonster((1, 2), type);
        run.Grid.SetHits((1, 2), hits);
        return run;
    }

    /// <summary>Removes every monster from the floor the session is on.</summary>
    internal static DungeonRun ClearMonsters(OutSession session)
    {
        var run = session.ActiveDungeon ?? throw new InvalidOperationException("The session is not in a dungeon.");
        for (int x = 0; x < 11; x++)
        {
            for (int y = 0; y < 11; y++)
            {
                run.Grid.SetMonster((x, y), DungeonLevel.Empty);
            }
        }

        return run;
    }

    internal static TimeProvider Clock => new FixtureClock();

    internal static TimeProvider ClockAt(int milliseconds) => new FixtureClock(milliseconds);

    private sealed class FixtureClock(int milliseconds = 0) : TimeProvider
    {
        /// <inheritdoc/>
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(milliseconds);
    }
}
