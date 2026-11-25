using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class FrameComposer
{
    // Host-only labels (D3): the page title and its key help.
    private const string SlotsTitle = "SAVE SLOTS", SlotsHelp1 = "Up/Down or 1-4: select slot", SlotsHelp2 = "Tab: options    Esc or ~: close and continue";

    // The "Save slots" page (auto-decision #163): the four slots, then the details of the selected one. The text comes from the
    // Domain (SlotDetailText) so the game's own strings are used where the game has them.
    private static List<PanelLine> SlotLines(GameOverlay overlay)
    {
        var lines = new List<PanelLine> { Plain(0, SlotsTitle, TitleColor), Plain(0, string.Empty, TextColor) };
        foreach (var summary in overlay.SlotSummaries)
        {
            bool selected = summary.Slot == overlay.SelectedSlot;
            int ink = summary.State switch
            {
                SlotState.Usable => selected ? TitleColor : TextColor,
                SlotState.Unusable => BadColor,
                _ => GreyColor
            };
            lines.Add(new PanelLine(selected, [(0, Fit(SlotDetailText.ListEntry(summary), InnerColumns), ink)]));
        }

        lines.Add(Plain(0, string.Empty, TextColor));
        if (overlay.SlotSummaries.FirstOrDefault(summary => summary.Slot == overlay.SelectedSlot) is { } current)
        {
            foreach (string line in SlotDetailText.DetailLines(current))
            {
                lines.AddRange(Wrap(line, InnerColumns).Select(text => Plain(0, text, current.State == SlotState.Unusable ? BadColor : TextColor)));
            }
        }

        lines.Add(Plain(0, string.Empty, TextColor));
        lines.Add(Plain(0, SlotsHelp1, NoteColor));
        lines.Add(Plain(0, SlotsHelp2, NoteColor));
        return lines;
    }
}
