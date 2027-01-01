namespace WorldDomination.Ultima.One.Presentation.Frames;

public sealed partial class FrameComposer
{
    // Host-only labels (D3): the page title and its key help. The panel shows a window of this many fields, scrolled with the selection.
    private const string CharacterTitle = "EDIT CHARACTER", CharacterHelp1 = "Up/Down: select    Left/Right: change (Shift x10, Ctrl x100)";
    private const string CharacterHelp2 = "Home/End: lowest/highest";
    private const int CharacterWindow = 24;

    // The "Edit character" page (U1-18, #165): the editable fields, with the note that nothing is saved until Q.
    private static List<PanelLine> CharacterLines(GameOverlay overlay)
    {
        var lines = new List<PanelLine>
        {
            Plain(0, Fit($"{CharacterTitle}: {overlay.CharacterName}", InnerColumns), TitleColor),
            Plain(0, string.Empty, TextColor)
        };
        var rows = overlay.CharacterRows;
        int first = Math.Clamp(overlay.SelectedField - CharacterWindow / 2, 0, Math.Max(rows.Count - CharacterWindow, 0));
        for (int i = first; i < Math.Min(first + CharacterWindow, rows.Count); i++)
        {
            lines.Add(OptionLine(rows[i], i == overlay.SelectedField));
        }

        lines.Add(Plain(0, rows.Count > CharacterWindow ? Fit($"Field {overlay.SelectedField + 1} of {rows.Count}", InnerColumns) : string.Empty, NoteColor));
        lines.Add(Plain(0, CharacterHelp1, NoteColor));
        lines.Add(Plain(0, CharacterHelp2, NoteColor));
        lines.Add(Plain(0, TabHelp(overlay), NoteColor));
        lines.Add(Plain(0, Fit(GameOverlay.CharacterSaveNote, InnerColumns), NoteColor));
        lines.Add(Plain(0, overlay.CharacterBusy ? GameOverlay.CharacterBusyNote : overlay.CharacterEditsUnsaved ? GameOverlay.CharacterUnsavedNote : string.Empty, BadColor));
        lines.Add(Plain(0, Fit(overlay.Status, InnerColumns), overlay.StatusIsError ? BadColor : GoodColor));
        return lines;
    }
}
