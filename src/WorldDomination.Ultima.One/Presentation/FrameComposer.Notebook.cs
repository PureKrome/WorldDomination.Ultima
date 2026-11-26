using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class FrameComposer
{
    // Host-only labels (D3, pending approval): the page titles, the empty-page word and the key help.
    private const string MapTitle = "DUNGEON MAP", QuestTitle = "QUEST LOG", NothingYet = "(none)";
    private const string CloseHelp = "Esc or ~: close and continue", ScrollHelp = "Up/Down: scroll";

    // The map is drawn as pixels on a grid of CellPixels squares, under these text lines: the title, a blank, the caption, the facing.
    private const int CellPixels = 16, MapPixels = DungeonMap.Size * CellPixels, MapFirstLine = 4, MapLines = MapPixels / PixelBuffer.CellSize;
    private const int FloorColor = 0x000066, WallColor = 0xaaaaaa, DoorColor = 0xaa5500, LadderColor = 0x55ff55, PlayerColor = 0xffff55;

    // A secret door is an S (host-only, D3): grey on dark grey while hidden (shown only when the map reveals), white on the door colour once found.
    private const char SecretLetter = 'S';
    private const int HiddenSecretColor = 0xaaaaaa, HiddenSecretFill = 0x555555, FoundSecretColor = 0xffffff;

    /// <summary>The width in text columns of a panel's contents, for the notebook pages to wrap to.</summary>
    internal const int InnerWidth = InnerColumns;

    internal static IEnumerable<string> WrapText(string text, int columns) => Wrap(text, columns);

    private static string PageName(OverlayPage page) => page switch
    {
        OverlayPage.SaveSlots => "save slots",
        OverlayPage.DungeonMap => "dungeon map",
        OverlayPage.QuestLog => "quest log",
        OverlayPage.EditCharacter => "edit character",
        OverlayPage.CreationInfo => "creation info",
        _ => "options"
    };

    // The key help line that follows the page's own help: Tab names the next page.
    private static string TabHelp(GameOverlay overlay) => $"Tab: {PageName(overlay.NextPage)}    {CloseHelp}";

    // The key help at the foot of a notebook page: the page's own keys (if any), then the close key once, after the Tab hint when there are other pages.
    private static IEnumerable<PanelLine> NotebookHelp(GameOverlay overlay, string? pageKeys)
    {
        if (overlay.Pages.Count > 1)
        {
            if (pageKeys is not null)
            {
                yield return Plain(0, pageKeys, NoteColor);
            }

            yield return Plain(0, TabHelp(overlay), NoteColor);
        }
        else
        {
            yield return Plain(0, pageKeys is null ? CloseHelp : pageKeys + "    " + CloseHelp, NoteColor);
        }
    }

    private static List<PanelLine> QuestLogLines(GameOverlay overlay)
    {
        var lines = new List<PanelLine> { Plain(0, QuestTitle, TitleColor), Plain(0, string.Empty, TextColor) };
        var all = OverlayNotebook.QuestLines(overlay.Scene?.Out);
        if (all.Count == 0)
        {
            lines.Add(Plain(0, NothingYet, GreyColor));
        }

        foreach (var (text, kind) in all.Skip(overlay.QuestScroll).Take(OverlayNotebook.QuestWindow))
        {
            lines.Add(Plain(0, text, kind switch
            {
                QuestLineKind.OpenHeading => TitleColor,
                QuestLineKind.DoneHeading => GoodColor,
                _ => TextColor
            }));
        }

        lines.Add(Plain(0, string.Empty, TextColor));
        lines.AddRange(NotebookHelp(overlay, all.Count > OverlayNotebook.QuestWindow ? ScrollHelp : null));
        return lines;
    }

    // The text lines of the map page; the map itself is pixels, drawn over the blank lines left for it.
    private static List<PanelLine> MapPageLines(GameOverlay overlay)
    {
        var lines = new List<PanelLine> { Plain(0, MapTitle, TitleColor), Plain(0, string.Empty, TextColor) };
        var shown = OverlayNotebook.Map(overlay.Scene?.Out);
        if (shown is null)
        {
            lines.Add(Plain(0, NothingYet, GreyColor));
            lines.Add(Plain(0, string.Empty, TextColor));
        }
        else
        {
            lines.Add(Plain(0, Fit(OutSession.DungeonName(shown.Map.EntranceX, shown.Map.EntranceY) + "   " + OutSession.DungeonLevelText(shown.Map.Level), InnerColumns), TextColor));
            lines.Add(Plain(0, shown.Position is not null ? FacingName(overlay) : string.Empty, TextColor));
        }

        for (int i = 0; i < MapLines; i++)
        {
            lines.Add(Plain(0, string.Empty, TextColor));
        }

        // The legend, when the map draws letters, sits between the grid and the key help.
        if (shown is not null)
        {
            var legend = PackLegend(MapLegend(shown, overlay.MapRevealsEnabled ? overlay.Scene?.Out : null), InnerColumns);
            if (legend.Count > 0)
            {
                lines.Add(Plain(0, string.Empty, TextColor));
                lines.AddRange(legend.Select(parts => new PanelLine(false, parts)));
            }
        }

        lines.Add(Plain(0, string.Empty, TextColor));
        lines.AddRange(NotebookHelp(overlay, null));
        return lines;
    }

    private static string FacingName(GameOverlay overlay) => (overlay.Scene?.Out?.DungeonFacingLabel ?? string.Empty).Trim();

    // Draws the remembered cells and the player over the blank lines of the map page (left and top are the panel's text cell origin).
    private void DrawDungeonMap(GameOverlay overlay, int left, int top)
    {
        if (OverlayNotebook.Map(overlay.Scene?.Out) is not { } shown)
        {
            return;
        }

        const int cell = PixelBuffer.CellSize;
        DrawMapGrid(Overlay, shown, overlay.MapRevealsEnabled ? overlay.Scene?.Out : null, left * cell + (PanelColumns * cell - MapPixels) / 2, (top + 1 + MapFirstLine) * cell);
    }

    // Draws the remembered cells of a level and, when the player is on it, the player, with the grid's top left at (originX, originY).
    // With a session to reveal from (the mapReveals option), unfound secret doors show as a grey S and, on the level the player is on,
    // each monster standing on an explored cell shows as its letter.
    private void DrawMapGrid(CellCanvas target, OverlayNotebook.MapShown shown, OutSession? reveal, int originX, int originY)
    {
        for (int y = 0; y < DungeonMap.Size; y++)
        {
            for (int x = 0; x < DungeonMap.Size; x++)
            {
                DrawMapCell(target, shown.Map.At(x, y), reveal is not null, originX + x * CellPixels, originY + y * CellPixels);
            }
        }

        if (reveal is not null && shown.Position is not null)
        {
            foreach (var (x, y, type) in reveal.DungeonMonsters)
            {
                if (shown.Map.At(x, y) != DungeonMapFeature.Unseen)
                {
                    var (letter, color) = MonsterMarks.For(type);
                    DrawMapLetter(target, letter, color, FloorColor, originX + x * CellPixels, originY + y * CellPixels);
                }
            }
        }

        if (shown.Position is { } position && shown.Facing is { } facing)
        {
            DrawPlayer(target, originX + position.X * CellPixels, originY + position.Y * CellPixels, facing);
        }
    }

    // A letter centred on a filled cell: a secret door's S or a monster's mark.
    private void DrawMapLetter(CellCanvas target, char letter, int color, int fill, int x, int y)
    {
        target.FillRect(x + 1, y + 1, CellPixels - 2, CellPixels - 2, fill);
        target.DrawGlyphAt(_glyphs, letter, x + (CellPixels - PixelBuffer.CellSize) / 2, y + (CellPixels - PixelBuffer.CellSize) / 2, color);
    }

    /// <summary>What a remembered cell is drawn as: an unfound secret door looks like the wall the game draws unless the map reveals it.</summary>
    /// <param name="feature">The remembered feature.</param>
    /// <param name="reveal">Whether the map reveals what the game hides.</param>
    /// <returns>The feature to draw.</returns>
    internal static DungeonMapFeature ShownFeature(DungeonMapFeature feature, bool reveal) =>
        feature == DungeonMapFeature.SecretDoor && !reveal ? DungeonMapFeature.Wall : feature;

    private void DrawMapCell(CellCanvas target, DungeonMapFeature feature, bool reveal, int x, int y)
    {
        const int gap = 1, size = CellPixels - 2 * gap;
        switch (ShownFeature(feature, reveal))
        {
            case DungeonMapFeature.Open:
                target.FillRect(x + gap, y + gap, size, size, FloorColor);
                break;
            case DungeonMapFeature.Wall:
                target.FillRect(x + gap, y + gap, size, size, WallColor);
                break;
            case DungeonMapFeature.SecretDoor:
                DrawMapLetter(target, SecretLetter, HiddenSecretColor, HiddenSecretFill, x, y);
                break;
            case DungeonMapFeature.FoundSecretDoor:
                DrawMapLetter(target, SecretLetter, FoundSecretColor, DoorColor, x, y);
                break;
            case DungeonMapFeature.Door:
                target.FillRect(x + gap, y + gap, size, size, DoorColor);
                target.FillRect(x + 5, y + 5, CellPixels - 10, CellPixels - 10, FloorColor);
                break;
            case DungeonMapFeature.LadderUp or DungeonMapFeature.LadderDown:
                DrawLadder(target, x, y, feature == DungeonMapFeature.LadderUp);
                break;
        }
    }

    // A ladder (two rails and three rungs) on open floor, with a small triangle at its top for up and at its foot for down.
    private static void DrawLadder(CellCanvas target, int x, int y, bool up)
    {
        target.FillRect(x + 1, y + 1, CellPixels - 2, CellPixels - 2, FloorColor);
        target.FillRect(x + 4, y + 4, 2, 8, LadderColor);
        target.FillRect(x + 10, y + 4, 2, 8, LadderColor);
        foreach (int rung in new[] { 5, 8, 11 })
        {
            target.FillRect(x + 6, y + rung, 4, 1, LadderColor);
        }

        for (int i = 0; i < 3; i++)
        {
            int row = up ? y + 1 + i : y + 14 - i;
            target.FillRect(x + 8 - (i + 1), row, 2 * (i + 1), 1, LadderColor);
        }
    }

    // A filled triangle that points the way the player faces: north is up, as the grid's y grows southwards.
    private static void DrawPlayer(CellCanvas target, int x, int y, OutDirection facing)
    {
        const int half = 5;
        for (int i = 0; i <= 2 * half; i++)
        {
            int span = i / 2 + 1;
            switch (facing)
            {
                case OutDirection.North:
                    target.FillRect(x + 8 - span, y + 3 + i, 2 * span, 1, PlayerColor);
                    break;
                case OutDirection.South:
                    target.FillRect(x + 8 - span, y + 13 - i, 2 * span, 1, PlayerColor);
                    break;
                case OutDirection.West:
                    target.FillRect(x + 3 + i, y + 8 - span, 1, 2 * span, PlayerColor);
                    break;
                default:
                    target.FillRect(x + 13 - i, y + 8 - span, 1, 2 * span, PlayerColor);
                    break;
            }
        }
    }
}
