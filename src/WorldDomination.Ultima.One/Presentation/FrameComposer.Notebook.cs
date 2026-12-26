using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class FrameComposer
{
    // Host-only labels (D3): the side panel's part titles, the empty-part word and the close key help of the overlay pages.
    private const string MapTitle = "DUNGEON MAP", QuestTitle = "QUEST LOG", NothingYet = "(none)";
    private const string CloseHelp = "Esc or ~: close and continue";

    // The map is drawn as pixels on a grid of CellPixels squares; MapLines is the number of text rows it covers.
    private const int CellPixels = 16, MapPixels = DungeonMap.Size * CellPixels, MapLines = MapPixels / PixelBuffer.CellSize;
    // The cell art (floor, wall, door, ladder, player) is shared with Ultima II's F3 map: DungeonMapArt.
    private const int FloorColor = DungeonMapArt.FloorColor, DoorColor = DungeonMapArt.DoorColor;

    // A secret door is an S (host-only, D3): grey on dark grey while hidden (shown only when the map reveals), white on the door colour once found.
    private const char SecretLetter = 'S';
    private const int HiddenSecretColor = 0xaaaaaa, HiddenSecretFill = 0x555555, FoundSecretColor = 0xffffff;

    // A force field is a red = on dark red (host-only, D3, #187, #188), drawn whenever the map has seen one: the view shows fields, so this reveals nothing.
    private const char FieldLetter = '=';
    private const int FieldColor = 0xff5555, FieldFill = 0x550000;

    /// <summary>The width in text columns of a panel's contents, for the overlay pages to wrap to.</summary>
    internal const int InnerWidth = InnerColumns;

    internal static IEnumerable<string> WrapText(string text, int columns) => Wrap(text, columns);

    private static string PageName(OverlayPage page) => page switch
    {
        OverlayPage.SaveSlots => "save slots",
        OverlayPage.EditCharacter => "edit character",
        OverlayPage.CreationInfo => "creation info",
        _ => "options"
    };

    // The key help line that follows the page's own help: Tab names the next page.
    private static string TabHelp(GameOverlay overlay) => $"Tab: {PageName(overlay.NextPage)}    {CloseHelp}";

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
        switch (ShownFeature(feature, reveal))
        {
            case DungeonMapFeature.Open:
                DungeonMapArt.DrawOpen(target.FillRect, x, y, CellPixels);
                break;
            case DungeonMapFeature.Wall:
                DungeonMapArt.DrawWall(target.FillRect, x, y, CellPixels);
                break;
            case DungeonMapFeature.SecretDoor:
                DrawMapLetter(target, SecretLetter, HiddenSecretColor, HiddenSecretFill, x, y);
                break;
            case DungeonMapFeature.FoundSecretDoor:
                DrawMapLetter(target, SecretLetter, FoundSecretColor, DoorColor, x, y);
                break;
            case DungeonMapFeature.ForceField:
                DrawMapLetter(target, FieldLetter, FieldColor, FieldFill, x, y);
                break;
            case DungeonMapFeature.Door:
                DungeonMapArt.DrawDoor(target.FillRect, x, y, CellPixels);
                break;
            case DungeonMapFeature.LadderUp or DungeonMapFeature.LadderDown:
                bool up = feature == DungeonMapFeature.LadderUp;
                DungeonMapArt.DrawLadder(target.FillRect, x, y, CellPixels, up, !up);
                break;
        }
    }

    // The player's arrow: north is up, as the grid's y grows southwards.
    private static void DrawPlayer(CellCanvas target, int x, int y, OutDirection facing) =>
        DungeonMapArt.DrawPlayer(target.FillRect, x, y, CellPixels, facing switch
        {
            OutDirection.North => MapFacing.North,
            OutDirection.South => MapFacing.South,
            OutDirection.West => MapFacing.West,
            _ => MapFacing.East
        });
}
