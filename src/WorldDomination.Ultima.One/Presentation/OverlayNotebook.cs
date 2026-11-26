using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// What the "Dungeon map" and "Quest log" pages show (auto-decision #164), worked out from the running OUT session without changing it.
/// The words are the game's own (castle, dungeon, level and facing names, the king's quest texts); the only host text is listed in D3.
/// </summary>
internal static class OverlayNotebook
{
    /// <summary>The quest log lines shown at once.</summary>
    internal const int QuestWindow = 34;

    /// <summary>The marker before a castle on the quest log (host-only, D3): in progress, then done.</summary>
    internal const string OpenMarker = "[ ] ", DoneMarker = "[x] ";

    /// <summary>The map to draw and where the player is on it.</summary>
    /// <param name="Map">The level's remembered cells.</param>
    /// <param name="Position">The player's cell, when the player is on that level now.</param>
    /// <param name="Facing">The player's facing, when <paramref name="Position"/> is set.</param>
    internal sealed record MapShown(DungeonMap Map, (int X, int Y)? Position, OutDirection? Facing);

    /// <summary>The level to draw: the one the player is on now, else the most recently seen; null when none has been seen.</summary>
    internal static MapShown? Map(OutSession? session)
    {
        if (session is null)
        {
            return null;
        }

        var maps = session.DungeonMaps;
        if (session.Zone == OutZone.Dungeon && session.DungeonFloor is { } floor
            && maps.FirstOrDefault(map => map.EntranceX == session.Position.X && map.EntranceY == session.Position.Y && map.Level == floor) is { } here)
        {
            return new(here, session.DungeonPosition, session.DungeonFacing);
        }

        return maps.Count == 0 ? null : new(maps[^1], null, null);
    }

    /// <summary>The quest log as wrapped lines with their colour class, in the order they are drawn.</summary>
    internal static IReadOnlyList<(string Text, QuestLineKind Kind)> QuestLines(OutSession? session) =>
        QuestLines(session?.QuestLog ?? [], FrameComposer.InnerWidth);

    /// <summary>The quest log for the side panel: wrapped to its narrower width, with the quests still open before the done ones.</summary>
    /// <param name="session">The running OUT session, or null.</param>
    /// <param name="columns">The width to wrap to.</param>
    internal static IReadOnlyList<(string Text, QuestLineKind Kind)> OpenFirstQuestLines(OutSession? session, int columns) =>
        QuestLines((session?.QuestLog ?? []).OrderBy(entry => entry.Done), columns);

    private static List<(string Text, QuestLineKind Kind)> QuestLines(IEnumerable<OutQuestEntry> entries, int columns)
    {
        List<(string, QuestLineKind)> lines = [];
        foreach (var entry in entries)
        {
            lines.AddRange(FrameComposer.WrapText((entry.Done ? DoneMarker : OpenMarker) + entry.Heading, columns)
                .Select(text => (text, entry.Done ? QuestLineKind.DoneHeading : QuestLineKind.OpenHeading)));
            foreach (string line in entry.Lines)
            {
                lines.AddRange(FrameComposer.WrapText(line, columns - DoneMarker.Length)
                    .Select(text => (new string(' ', DoneMarker.Length) + text, QuestLineKind.Body)));
            }
        }

        return lines;
    }
}

/// <summary>How a line of the quest log is coloured.</summary>
internal enum QuestLineKind
{
    OpenHeading,
    DoneHeading,
    Body
}
