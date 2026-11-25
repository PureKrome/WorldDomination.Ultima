using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class FrameComposer
{
    // Host-only labels (D3, pending approval): the page titles, the empty-page word and the key help.
    private const string MapTitle = "DUNGEON MAP", QuestTitle = "QUEST LOG", NothingYet = "(none)";
    private const string MapHelp = "Esc or ~: close and continue", QuestHelp = "Up/Down: scroll    Esc or ~: close and continue";

    // The map is drawn as pixels on a grid of CellPixels squares, under these text lines: the title, a blank, the caption, the facing.
    private const int CellPixels = 16, MapFirstLine = 4, MapLines = DungeonMap.Size * CellPixels / PixelBuffer.CellSize;
    private const int FloorColor = 0x000066, WallColor = 0xaaaaaa, DoorColor = 0xaa5500, LadderColor = 0x55ff55, PlayerColor = 0xffff55;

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
    private static string TabHelp(GameOverlay overlay) => $"Tab: {PageName(overlay.NextPage)}    Esc or ~: close and continue";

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
        lines.Add(Plain(0, all.Count > OverlayNotebook.QuestWindow ? QuestHelp : MapHelp, NoteColor));
        if (overlay.Pages.Count > 1)
        {
            lines.Add(Plain(0, TabHelp(overlay), NoteColor));
        }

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

        lines.Add(Plain(0, string.Empty, TextColor));
        lines.Add(Plain(0, MapHelp, NoteColor));
        if (overlay.Pages.Count > 1)
        {
            lines.Add(Plain(0, TabHelp(overlay), NoteColor));
        }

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
        int originX = left * cell + (PanelColumns * cell - DungeonMap.Size * CellPixels) / 2, originY = (top + 1 + MapFirstLine) * cell;
        for (int y = 0; y < DungeonMap.Size; y++)
        {
            for (int x = 0; x < DungeonMap.Size; x++)
            {
                DrawMapCell(shown.Map.At(x, y), originX + x * CellPixels, originY + y * CellPixels);
            }
        }

        if (shown.Position is { } position && shown.Facing is { } facing)
        {
            DrawPlayer(originX + position.X * CellPixels, originY + position.Y * CellPixels, facing);
        }
    }

    private void DrawMapCell(DungeonMapFeature feature, int x, int y)
    {
        const int gap = 1, size = CellPixels - 2 * gap;
        switch (feature)
        {
            case DungeonMapFeature.Open:
                Overlay.FillRect(x + gap, y + gap, size, size, FloorColor);
                break;
            case DungeonMapFeature.Wall:
                Overlay.FillRect(x + gap, y + gap, size, size, WallColor);
                break;
            case DungeonMapFeature.Door:
                Overlay.FillRect(x + gap, y + gap, size, size, DoorColor);
                Overlay.FillRect(x + 5, y + 5, CellPixels - 10, CellPixels - 10, FloorColor);
                break;
            case DungeonMapFeature.LadderUp or DungeonMapFeature.LadderDown:
                DrawLadder(x, y, feature == DungeonMapFeature.LadderUp);
                break;
        }
    }

    // A ladder (two rails and three rungs) on open floor, with a small triangle at its top for up and at its foot for down.
    private void DrawLadder(int x, int y, bool up)
    {
        Overlay.FillRect(x + 1, y + 1, CellPixels - 2, CellPixels - 2, FloorColor);
        Overlay.FillRect(x + 4, y + 4, 2, 8, LadderColor);
        Overlay.FillRect(x + 10, y + 4, 2, 8, LadderColor);
        foreach (int rung in new[] { 5, 8, 11 })
        {
            Overlay.FillRect(x + 6, y + rung, 4, 1, LadderColor);
        }

        for (int i = 0; i < 3; i++)
        {
            int row = up ? y + 1 + i : y + 14 - i;
            Overlay.FillRect(x + 8 - (i + 1), row, 2 * (i + 1), 1, LadderColor);
        }
    }

    // A filled triangle that points the way the player faces: north is up, as the grid's y grows southwards.
    private void DrawPlayer(int x, int y, OutDirection facing)
    {
        const int half = 5;
        for (int i = 0; i <= 2 * half; i++)
        {
            int span = i / 2 + 1;
            switch (facing)
            {
                case OutDirection.North:
                    Overlay.FillRect(x + 8 - span, y + 3 + i, 2 * span, 1, PlayerColor);
                    break;
                case OutDirection.South:
                    Overlay.FillRect(x + 8 - span, y + 13 - i, 2 * span, 1, PlayerColor);
                    break;
                case OutDirection.West:
                    Overlay.FillRect(x + 3 + i, y + 8 - span, 1, 2 * span, PlayerColor);
                    break;
                default:
                    Overlay.FillRect(x + 13 - i, y + 8 - span, 1, 2 * span, PlayerColor);
                    break;
            }
        }
    }
}
