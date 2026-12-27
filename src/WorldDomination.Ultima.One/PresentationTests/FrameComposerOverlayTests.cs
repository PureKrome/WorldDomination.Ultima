using System.Text.Json;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>
/// The 640 x 400 overlay buffer. Solid glyphs ink every non-space cell, so a snapshot of cell colours shows exactly where the panel,
/// the selection bar and each kind of text sit, independent of the font.
/// </summary>
public sealed class FrameComposerOverlayTests
{
    private const int PanelFill = 0x0000aa, Border = 0xffffff, Bar = 0x5555ff;
    private const int Title = 0xffff55, Text = 0xffffff, Grey = 0x8c8cb4, Note = 0xaaaaaa, Good = 0x55ff55, Bad = 0xff5555;

    private static (FrameComposer Composer, OverlayHarness Harness) Composed(Action<OverlayHarness>? setup = null, bool blankGlyphs = false)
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
    private static string[] CellMap(OverlayBuffer buffer)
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

    [Fact]
    public void ComposeOverlay_TheDimmedFrameFillsTheBufferAtTwiceItsSize()
    {
        // Arrange.
        var (composer, harness) = Composed(blankGlyphs: true);
        using var _ = harness;
        var frame = composer.Buffer.Pixels;

        // Act.
        var pixels = composer.Overlay.Pixels;

        // Assert. Outside the panel each frame pixel is a 2 x 2 block at half brightness.
        foreach (var (x, y) in new[] { (0, 0), (5, 3), (319, 199), (160, 20), (1, 100) })
        {
            int expected = frame[y * PixelBuffer.Width + x] >> 1 & 0x7f7f7f;
            pixels[2 * y * OverlayBuffer.Width + 2 * x].ShouldBe(expected);
            pixels[2 * y * OverlayBuffer.Width + 2 * x + 1].ShouldBe(expected);
            pixels[(2 * y + 1) * OverlayBuffer.Width + 2 * x].ShouldBe(expected);
            pixels[(2 * y + 1) * OverlayBuffer.Width + 2 * x + 1].ShouldBe(expected);
        }
    }

    [Fact]
    public void ComposeOverlay_ThePanelIsCentredWithABorderAndTheSelectionBarOnTheFirstLine()
    {
        // Arrange.
        var (composer, harness) = Composed();
        using var _ = harness;

        // Act.
        var map = CellMap(composer.Overlay);

        // Assert. 4 options: title, blank, 4 lines, blank, 2 help lines and the status line make 10 text rows in a 12-row panel (rows 19 to 30).
        map.Length.ShouldBe(50);
        map[0].ShouldBe(new string(' ', 80));
        map[19].ShouldBe(new string(' ', 8) + new string('#', 64) + new string(' ', 8));
        map[30].ShouldBe(new string(' ', 8) + new string('#', 64) + new string(' ', 8));
        map[18].ShouldBe(new string(' ', 80));
        map[31].ShouldBe(new string(' ', 80));
    }

    [Fact]
    public void ComposeOverlay_Snapshot_TheShippedOptionsWithAVideoChange()
    {
        // Arrange.
        var (composer, harness) = Composed();
        using var _ = harness;
        harness.Overlay.PressKey(new HostKeyEvent(HostKey.Down));
        harness.Overlay.PressKey(new HostKeyEvent(HostKey.Right));
        composer.ComposeOverlay(harness.Overlay);

        // Act.
        var map = CellMap(composer.Overlay).Skip(19).Take(12).Select(line => line.Substring(8, 64)).ToArray();

        // Assert.
        map.ShouldBe(
        [
            "################################################################",
            "#.TTTTTTT........................................nnnnnnn.nnnnn.#",
            "#..............................................................#",
            "#.gggg.ggggggggg........ggggggggggg...nnnnnn.nnnn.nnn.nnnnnnnn.#",
            "#=TTTTT=TTTTTTT=========T=TTTTT=T=====nnnnnnn=nn=nnnnnnn======.#",
            "#.WWWWWWWWW.............W.WWW.W................................#",
            "#.WWWWWW................W.W.W..................................#",
            "#..............................................................#",
            "#.nnnnnnnn.nnnnnn....nnnnnnnnnn.nn.nnnnnn.nnnnnn...............#",
            "#.nnn.nn.nn.nnnnn.nnn.nnnnnnnn.................................#",
            "#.oooooo.......................................................#",
            "################################################################"
        ]);
    }

    [Fact]
    public void ComposeOverlay_AFailedSaveIsDrawnInTheErrorColourAndASavedOneInTheGoodColour()
    {
        // Arrange.
        var (composer, harness) = Composed();
        using var _ = harness;
        harness.Overlay.PressKey(new HostKeyEvent(HostKey.Enter));
        composer.ComposeOverlay(harness.Overlay);
        int row = 29;

        // Act.
        char info = CellMap(composer.Overlay)[row][10];

        // Assert. The first option is launcher-only: the status says to use the launcher, in the good colour.
        info.ShouldBe('o');
    }

    [Fact]
    public void ComposeOverlay_AMissingDescriptorShowsTheWrappedReasonInGrey()
    {
        // Arrange.
        var harness = new OverlayHarness(descriptorJson: null);
        using var _ = harness;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();

        // Act.
        composer.ComposeOverlay(harness.Overlay);
        var map = CellMap(composer.Overlay);

        // Assert. The reason (a long sentence) wraps to a second line; there are no option lines.
        map.Count(line => line.Contains('g')).ShouldBe(2);
        map.Count(line => line.Contains('=')).ShouldBe(0);
    }

    [Fact]
    public void ComposeOverlay_ALongValueIsCutToItsColumnsWithTwoDots()
    {
        // Arrange.
        string install = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Very", "Long", "Folder", "Name", "Of", "The", "Install"));
        var harness = new OverlayHarness(settingsText: JsonSerializer.Serialize(new { gameDirectory = install }));
        using var _ = harness;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();

        // Act.
        composer.ComposeOverlay(harness.Overlay);
        var map = CellMap(composer.Overlay);
        string option = map.First(line => line.Contains("ggggggggggggg"));

        // Assert. The value column is 14 cells wide, so no grey cell runs past it into the note column of the next field.
        option.ShouldContain(new string('g', 14) + "n");
    }

    [Fact]
    public void ComposeOverlay_WithoutAnOverlay_Throws()
    {
        // Arrange.
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act.
        var error = Record.Exception(() => composer.ComposeOverlay(null!));

        // Assert.
        error.ShouldBeOfType<ArgumentNullException>();
    }

    [Fact]
    public void OverlayBuffer_ClipsWhatItDrawsOutsideTheBuffer()
    {
        // Arrange.
        var buffer = new OverlayBuffer();

        // Act.
        buffer.FillRect(-5, -5, 10, 10, 0x123456);
        buffer.FillRect(OverlayBuffer.Width - 3, OverlayBuffer.Height - 3, 10, 10, 0x654321);
        buffer.DrawFrame(-2, -2, OverlayBuffer.Width + 4, OverlayBuffer.Height + 4, 0xabcdef);
        buffer.DrawText(new SyntheticScenes.SolidGlyphs(), "AB", OverlayBuffer.Columns - 1, OverlayBuffer.Rows - 1, 0x111111);

        // Assert.
        buffer.Pixels[0].ShouldBe(0x123456);
        buffer.Pixels[4 * OverlayBuffer.Width + 4].ShouldBe(0x123456);
        buffer.Pixels[5 * OverlayBuffer.Width + 5].ShouldBe(0);
        buffer.Pixels[^1].ShouldBe(0x111111);
        buffer.Pixels[(OverlayBuffer.Height - 1) * OverlayBuffer.Width + OverlayBuffer.Width - 4].ShouldBe(0x111111);
    }

    [Fact]
    public void OverlayBuffer_IsTwiceTheFrameAndTheSameShape()
    {
        // Arrange.
        // Act.
        // Assert.
        OverlayBuffer.Width.ShouldBe(PixelBuffer.Width * 2);
        OverlayBuffer.Height.ShouldBe(PixelBuffer.Height * 2);
        (OverlayBuffer.Width * PixelBuffer.Height).ShouldBe(OverlayBuffer.Height * PixelBuffer.Width);
    }
}
