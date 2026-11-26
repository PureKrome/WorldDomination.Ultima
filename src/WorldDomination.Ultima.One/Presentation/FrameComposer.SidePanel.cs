using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class FrameComposer
{
    // The side panel's text sits two columns in from each edge, inside the border; the map grid starts under the title, name and level lines.
    private const int SideLeft = 2, SideColumns = SidePanelBuffer.Columns - 2 * SideLeft, SideMapRow = 5;
    private const int SideFooterRow = SidePanelBuffer.Rows - 2, SideLastQuestRow = SideFooterRow - 2, SideLegendRows = 4;

    // Host-only text (D3, pending approval): the more-quests mark and the key hints.
    private const string MoreQuests = "...", MapKeyHint = "F11: map", QuestKeyHint = "F12: quests";

    /// <summary>Gets the 256 x 400 side panel that <see cref="ComposeSidePanel"/> draws into.</summary>
    public SidePanelBuffer Panel { get; } = new();

    /// <summary>
    /// Composes the side panel: the dungeon map (while the player is in a dungeon) above the quest log, open quests first, as far as they fit.
    /// The words are the game's own (dungeon, level and facing names, the king's quest texts) plus the host-only labels of the notebook pages.
    /// </summary>
    /// <param name="panel">What the panel shows.</param>
    public void ComposeSidePanel(SidePanel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        var target = Panel;
        target.FillRect(0, 0, SidePanelBuffer.Width, SidePanelBuffer.Height, PanelFill);
        target.DrawFrame(2, 2, SidePanelBuffer.Width - 4, SidePanelBuffer.Height - 4, PanelBorder);
        int row = 1;
        if (panel.ShowsMap)
        {
            row = DrawSideMap(panel.Out, panel.Reveals);
        }

        if (panel.ShowsQuests)
        {
            DrawSideQuests(panel.Out, row);
        }

        string hint = string.Join("  ", new[] { panel.HasMap ? MapKeyHint : null, panel.HasQuests ? QuestKeyHint : null }.OfType<string>());
        target.DrawText(_glyphs, Fit(hint, SideColumns), SideLeft, SideFooterRow, NoteColor);
    }

    // The map part: title, dungeon name, level and facing, the grid, then the legend (at most SideLegendRows rows). Returns the first free row under it.
    private int DrawSideMap(OutSession? session, bool reveals)
    {
        var target = Panel;
        int row = SideMapRow + MapLines + 1;
        target.DrawText(_glyphs, MapTitle, SideLeft, 1, TitleColor);
        if (OverlayNotebook.Map(session) is { Position: not null } shown)
        {
            target.DrawText(_glyphs, Fit(OutSession.DungeonName(shown.Map.EntranceX, shown.Map.EntranceY), SideColumns), SideLeft, 2, TextColor);
            string facing = (session?.DungeonFacingLabel ?? string.Empty).Trim();
            target.DrawText(_glyphs, Fit(OutSession.DungeonLevelText(shown.Map.Level) + "   " + facing, SideColumns), SideLeft, 3, TextColor);
            const int cell = PixelBuffer.CellSize;
            var reveal = reveals ? session : null;
            DrawMapGrid(target, shown, reveal, (SidePanelBuffer.Width - MapPixels) / 2, SideMapRow * cell);
            var legend = PackLegend(MapLegend(shown, reveal), SideColumns);
            foreach (var parts in legend.Take(SideLegendRows))
            {
                foreach (var (offset, text, color) in parts)
                {
                    target.DrawText(_glyphs, text, SideLeft + offset, row, color);
                }

                row++;
            }

            if (legend.Count > 0)
            {
                row++;
            }
        }
        else
        {
            target.DrawText(_glyphs, NothingYet, SideLeft, 2, GreyColor);
        }

        return row;
    }

    // The quest part from a row down: the title, a blank line, then the lines that fit; when some do not, the last row says so.
    private void DrawSideQuests(OutSession? session, int row)
    {
        var target = Panel;
        target.DrawText(_glyphs, QuestTitle, SideLeft, row, TitleColor);
        row += 2;
        var lines = OverlayNotebook.OpenFirstQuestLines(session, SideColumns);
        if (lines.Count == 0)
        {
            target.DrawText(_glyphs, NothingYet, SideLeft, row, GreyColor);
            return;
        }

        int room = SideLastQuestRow - row + 1;
        bool more = lines.Count > room;
        foreach (var (text, kind) in lines.Take(more ? room - 1 : room))
        {
            target.DrawText(_glyphs, text, SideLeft, row++, kind switch
            {
                QuestLineKind.OpenHeading => TitleColor,
                QuestLineKind.DoneHeading => GoodColor,
                _ => TextColor
            });
        }

        if (more && room > 0)
        {
            target.DrawText(_glyphs, MoreQuests, SideLeft, row, GreyColor);
        }
    }
}
