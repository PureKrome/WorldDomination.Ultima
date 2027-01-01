namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

internal static class FrameComposerOverlayFixture
{
    internal const int PanelFill = 0x0000aa, Border = 0xffffff, Bar = 0x5555ff;

    internal const int Title = 0xffff55, Text = 0xffffff, Grey = 0x8c8cb4, Note = 0xaaaaaa, Good = 0x55ff55, Bad = 0xff5555;

    internal static (FrameComposer Composer, OverlayHarness Harness) Composed(Action<OverlayHarness>? setup = null, bool blankGlyphs = false)
    {
        var harness = new OverlayHarness();
        setup?.Invoke(harness);
        var composer = new FrameComposer(blankGlyphs ? new SyntheticScenes.BlankGlyphs() : new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        composer.ComposeOverlay(harness.Overlay);
        return (composer, harness);
    }

    // One character per 8 x 8 cell, by the colour at its centre; # marks a cell that holds a piece of the panel border.
    internal static string[] CellMap(OverlayBuffer buffer)
    {
        int At(int x, int y) => buffer.Pixels[y * OverlayBuffer.Width + x];
        char Of(int cx, int cy)
        {
            int centre = At(cx * 8 + 4, cy * 8 + 4);
            return centre switch
            {
                Bar => '=',
                Title => 'T',
                Text => 'W',
                Grey => 'g',
                Note => 'n',
                Good => 'o',
                Bad => 'x',
                PanelFill when Enumerable.Range(0, 64).Any(i => At(cx * 8 + i % 8, cy * 8 + i / 8) == Border) => '#',
                PanelFill => '.',
                _ => ' '
            };
        }

        return [.. Enumerable.Range(0, OverlayBuffer.Rows).Select(cy => new string([.. Enumerable.Range(0, OverlayBuffer.Columns).Select(cx => Of(cx, cy))]))];
    }
}
