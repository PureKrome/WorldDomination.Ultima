namespace WorldDomination.Ultima.One.Presentation.Frames;

public sealed partial class FrameComposer
{
    // The "Creation info" page (enhancement 4, #175): the lines come from OverlayCreation (read from the GEN creation, never changing it).
    private static List<PanelLine> CreationLines(GameOverlay overlay)
    {
        var lines = new List<PanelLine>();
        if (overlay.CreationShown is { } creation)
        {
            foreach (var line in OverlayCreation.Lines(creation, overlay.CreationStat))
            {
                lines.Add(line.Kind switch
                {
                    CreationLineKind.Selected => new PanelLine(true, [(0, Fit(line.Text, InnerColumns), TitleColor)]),
                    CreationLineKind.Title or CreationLineKind.Heading => Plain(0, Fit(line.Text, InnerColumns), TitleColor),
                    CreationLineKind.Note => Plain(0, Fit(line.Text, InnerColumns), NoteColor),
                    _ => Plain(0, Fit(line.Text, InnerColumns), TextColor)
                });
            }
        }
        else
        {
            lines.Add(Plain(0, OverlayCreation.TitleText, TitleColor));
            lines.Add(Plain(0, OverlayCreation.CloseHelp, NoteColor));
        }

        if (overlay.Pages.Count > 1)
        {
            lines.Add(Plain(0, TabHelp(overlay), NoteColor));
        }

        return lines;
    }
}
