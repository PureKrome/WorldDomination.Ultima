using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

// The notebook (enhancements 6 and 8): read-only observers that feed the slot sidecar (U1-15) and the overlay pages. Nothing here
// changes the record, the random stream or any timing (U1-12).
public sealed partial class OutSession
{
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

    /// <summary>The level label as the game prints it (DS:0883 with the level), without the padding.</summary>
    /// <param name="level">The level, 1 to 10.</param>
    /// <returns>The text.</returns>
    public static string DungeonLevelText(int level) => OverlayLevel(OutText.LevelLabel, level).Trim();

    // 9054: the view is drawn after every command, so every drawn view marks its cells (never chests, coffins or monsters).
    private void RecordDungeonView(DungeonRun dungeon) =>
        _ = _sidecar.RecordDungeonCells(dungeon.Entrance.X, dungeon.Entrance.Y, dungeon.Level, DungeonSight.Seen(dungeon));
}
