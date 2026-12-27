using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class FrameComposer
{
    private const int PanelColumns = 64, InnerColumns = 60, LabelColumns = 22, ValueColumns = 14, NoteColumns = InnerColumns - LabelColumns - ValueColumns;
    private const int PanelFill = 0x0000aa, PanelBorder = 0xffffff, SelectionBar = 0x5555ff;
    private const int TitleColor = 0xffff55, TextColor = 0xffffff, GreyColor = 0x8c8cb4, NoteColor = 0xaaaaaa;
    private const int GoodColor = 0x55ff55, BadColor = 0xff5555;
    private const string Title = "OPTIONS", Help1 = "Up/Down: select    Left/Right or Enter: change", Help2 = "Esc or ~: close and continue";

    /// <summary>Gets the 640 x 400 overlay that <see cref="ComposeOverlay"/> draws into.</summary>
    public OverlayBuffer Overlay { get; } = new();

    /// <summary>
    /// Composes the in-game overlay (auto-decision M2-Q4): the frame last drawn into <see cref="Buffer"/> at twice its size and
    /// dimmed to half, with the options panel on top in 8 x 8 text cells. Call it after <see cref="Compose"/>.
    /// </summary>
    /// <param name="overlay">The overlay state to draw.</param>
    public void ComposeOverlay(GameOverlay overlay)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        DrawDimmedFrame();
        var lines = PanelLines(overlay);
        int rows = lines.Count + 2;
        int left = (OverlayBuffer.Columns - PanelColumns) / 2, top = (OverlayBuffer.Rows - rows) / 2;
        const int cell = PixelBuffer.CellSize;
        Overlay.FillRect(left * cell, top * cell, PanelColumns * cell, rows * cell, PanelFill);
        Overlay.DrawFrame(left * cell + 2, top * cell + 2, PanelColumns * cell - 4, rows * cell - 4, PanelBorder);
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            int column = left + (PanelColumns - InnerColumns) / 2, row = top + 1 + i;
            if (line.Selected)
            {
                Overlay.FillRect(column * cell - 4, row * cell, (InnerColumns + 1) * cell, cell, SelectionBar);
            }

            foreach (var (offset, text, color) in line.Parts)
            {
                Overlay.DrawText(_glyphs, text, column + offset, row, color);
            }
        }
    }

    private void DrawDimmedFrame()
    {
        var frame = Buffer.Pixels;
        var target = Overlay.Pixels;
        for (int y = 0; y < PixelBuffer.Height; y++)
        {
            for (int x = 0; x < PixelBuffer.Width; x++)
            {
                int dim = frame[y * PixelBuffer.Width + x] >> 1 & 0x7f7f7f;
                int at = y * OverlayBuffer.Scale * OverlayBuffer.Width + x * OverlayBuffer.Scale;
                target[at] = target[at + 1] = dim;
                target[at + OverlayBuffer.Width] = target[at + OverlayBuffer.Width + 1] = dim;
            }
        }
    }

    private readonly record struct PanelLine(bool Selected, List<(int Offset, string Text, int Color)> Parts);

    private static List<PanelLine> PanelLines(GameOverlay overlay)
    {
        if (overlay.Page == OverlayPage.SaveSlots)
        {
            return SlotLines(overlay);
        }

        if (overlay.Page == OverlayPage.EditCharacter)
        {
            return CharacterLines(overlay);
        }

        if (overlay.Page == OverlayPage.CreationInfo)
        {
            return CreationLines(overlay);
        }

        var lines = new List<PanelLine> { TitleLine(), Plain(0, string.Empty, TextColor) };
        if (overlay.Unavailable is { } reason)
        {
            lines.AddRange(Wrap(reason, InnerColumns).Select(text => Plain(0, text, GreyColor)));
        }
        else
        {
            var rows = overlay.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                lines.Add(OptionLine(rows[i], i == overlay.Selected));
            }
        }

        lines.Add(Plain(0, string.Empty, TextColor));
        lines.Add(Plain(0, Help1, NoteColor));
        lines.Add(Plain(0, Help2, NoteColor));
        if (overlay.Pages.Count > 1)
        {
            lines.Add(Plain(0, "Tab: " + PageName(overlay.NextPage), NoteColor));
        }

        lines.Add(Plain(0, Fit(overlay.Status, InnerColumns), overlay.StatusIsError ? BadColor : GoodColor));
        return lines;
    }

    // The options page title, with the port's release version at the right edge (port addition, #307).
    private static PanelLine TitleLine()
    {
        string version = ProductVersion.Label(ProductVersion.Current);
        return new PanelLine(false, [(0, Title, TitleColor), (InnerColumns - version.Length, version, NoteColor)]);
    }

    private static PanelLine Plain(int offset, string text, int color) => new(false, [(offset, text, color)]);

    private static PanelLine OptionLine(OverlayRow row, bool selected)
    {
        int ink = row.CanChange ? selected ? TitleColor : TextColor : GreyColor;
        string value = Fit(row.CanChange ? $"< {row.Value} >" : row.Value, ValueColumns);
        return new PanelLine(
            selected,
            [(0, Fit(row.Label, LabelColumns - 1), ink), (LabelColumns, value, ink), (LabelColumns + ValueColumns, Fit(row.Note, NoteColumns), NoteColor)]);
    }

    // Keeps text inside its columns; a longer one ends in two dots.
    private static string Fit(string text, int columns) => text.Length <= columns ? text : string.Concat(text.AsSpan(0, columns - 2), "..");

    private static IEnumerable<string> Wrap(string text, int columns)
    {
        var line = new System.Text.StringBuilder();
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > columns)
            {
                yield return line.ToString();
                line.Clear();
            }

            line.Append(line.Length > 0 ? " " : string.Empty).Append(Fit(word, columns));
        }

        if (line.Length > 0)
        {
            yield return line.ToString();
        }
    }
}
