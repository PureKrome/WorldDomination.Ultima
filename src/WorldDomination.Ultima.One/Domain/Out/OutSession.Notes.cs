using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

// The notebook (enhancements 6 and 8): read-only observers that feed the slot sidecar (U1-15) and the overlay pages. Nothing here
// changes the record, the random stream or any timing (U1-12).
public sealed partial class OutSession
{
    // The dungeon grid the map last recorded from; a different one is a level generated again (#183).
    private DungeonLevel? _recordedGrid;

    /// <summary>The dungeon levels seen so far, oldest visit first (the last is the most recent), recorded whatever the setting.</summary>
    public IReadOnlyList<DungeonMap> DungeonMaps => _sidecar.DungeonMaps;

    /// <summary>The eight castle quest words from the record, castle 1 first: -1 in progress, 1 done and not yet reported, 0 none.</summary>
    public IReadOnlyList<int> Quests => [.. Enumerable.Range(1, LastCastleQuest).Select(_record.Quest)];

    /// <summary>The quest log: the quests the record holds, then the rewards already given.</summary>
    public IReadOnlyList<OutQuestEntry> QuestLog => OutQuestLog.Build(Quests, QuestHistory);

    /// <summary>The name of the dungeon at an overworld position (DS:307c), as the game names it; "?" when there is none.</summary>
    /// <param name="x">The entrance x.</param>
    /// <param name="y">The entrance y.</param>
    /// <returns>The name.</returns>
    public static string DungeonName(int x, int y) => OutData.LocationNames[OutData.LocationAt((x, y))];

    /// <summary>
    /// The monsters on the current dungeon level, with their cells and their type (the index of the DS:3930 name table; 11 is the mimic),
    /// in map coordinates; empty outside a dungeon. Invisible ones are included. For the map's "reveals" option only: reading it changes nothing.
    /// </summary>
    public IReadOnlyList<(int X, int Y, int Type)> DungeonMonsters
    {
        get
        {
            List<(int X, int Y, int Type)> monsters = [];
            if (_dungeon is { } dungeon)
            {
                for (int y = 0; y < DungeonMap.Size; y++)
                {
                    for (int x = 0; x < DungeonMap.Size; x++)
                    {
                        int type = dungeon.Grid.MonsterAt((x, y));
                        if (type != DungeonLevel.Empty)
                        {
                            monsters.Add((x, y, type));
                        }
                    }
                }
            }

            return monsters;
        }
    }

    /// <summary>The name the game prints for a dungeon monster type (DS:3930, "Mimic" for type 11), for the map legend.</summary>
    /// <param name="type">The type, as in <see cref="DungeonMonsters"/>.</param>
    /// <returns>The name.</returns>
    public static string DungeonMonsterName(int type) => DungeonData.PrintedName(type);

    /// <summary>The level label as the game prints it (DS:0883 with the level), without the padding.</summary>
    /// <param name="level">The level, 1 to 10.</param>
    /// <returns>The text.</returns>
    public static string DungeonLevelText(int level) => OverlayLevel(OutText.LevelLabel, level).Trim();

    // 9054: the view is drawn after every command, so every drawn view marks its cells (never chests, coffins or monsters). A grid not
    // seen before is a level generated again (entering, or a ladder): the seen cells of that level take what the new grid holds, so found
    // secret doors are hidden again (#183) and force fields destroyed or created before are back or gone (#187), unless the keep level
    // changes option kept them in the grid.
    private void RecordDungeonView(DungeonRun dungeon)
    {
        if (!ReferenceEquals(dungeon.Grid, _recordedGrid))
        {
            _recordedGrid = dungeon.Grid;
            var grid = dungeon.Grid;
            _ = _sidecar.ResetDungeonLevel(dungeon.Entrance.X, dungeon.Entrance.Y, dungeon.Level, (x, y) => DungeonSight.Feature(grid[x, y]));
        }

        _ = _sidecar.RecordDungeonCells(dungeon.Entrance.X, dungeon.Entrance.Y, dungeon.Level, DungeonSight.Seen(dungeon));
    }

    // The player left the level (out of the dungeon, or dead): the game will hide its secret doors again, so the map does now (#183).
    private void ForgetFoundSecretDoors() => _ = _sidecar.HideFoundSecretDoors();
}
