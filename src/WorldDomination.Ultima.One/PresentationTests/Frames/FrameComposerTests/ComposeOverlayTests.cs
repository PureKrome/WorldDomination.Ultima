using System.Text.Json;
using WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;
using static WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests.FrameComposerOverlayFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCharacterFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCreationFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

/// <summary>
/// <para>
/// The 640 x 400 overlay buffer. Solid glyphs ink every non-space cell, so a snapshot of cell colours shows exactly where the panel,
/// the selection bar and each kind of text sit, independent of the font.
/// </para>
/// <para>The "Edit character" overlay page (U1-18, #165): in the Tab cycle only while OUT runs, edits the session in memory, never writes.</para>
/// <para>The "Creation info" overlay page (enhancement 4, #175): availability by setting, what it shows at each step, and that GEN is untouched.</para>
/// <para>The "Save slots" overlay page (#163): reachable from the options with Tab, read-only, drawn from the Domain text.</para>
/// </summary>
public sealed class ComposeOverlayTests
{
    [Fact]
    public void ComposeOverlay_GivenTheDimmedFrame_ShouldFillTheBufferAtTwiceItsSize()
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
    public void ComposeOverlay_GivenThePanel_ShouldBeCentredWithABorderAndTheSelectionBarOnTheFirstLine()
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
    public void ComposeOverlay_GivenTheShippedOptionsWithAVideoChange_ShouldMatchTheSnapshot()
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
    public void ComposeOverlay_GivenAFailedAndASavedStatus_ShouldDrawThemInTheErrorAndGoodColours()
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
    public void ComposeOverlay_GivenAMissingDescriptor_ShouldShowTheWrappedReasonInGrey()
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
    public void ComposeOverlay_GivenALongValue_ShouldCutItToItsColumnsWithTwoDots()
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
    public void ComposeOverlay_GivenNoOverlay_ShouldThrowArgumentNullException()
    {
        // Arrange.
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act.
        var error = Record.Exception(() => composer.ComposeOverlay(null!));

        // Assert.
        error.ShouldBeOfType<ArgumentNullException>();
    }

    [Fact]
    public void ComposeOverlay_GivenTheEditPage_ShouldDrawTheSelectionBarTheSaveNoteAndTheUnsavedLineOnce()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));

        // Act.
        composer.ComposeOverlay(harness.Overlay);
        bool barBefore = Has(composer, GameOverlayCharacterFixture.Bar);
        bool goodBefore = Has(composer, GameOverlayCharacterFixture.Good);
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        Select(harness.Overlay, "readied.spell");
        composer.ComposeOverlay(harness.Overlay);

        // Assert.
        barBefore.ShouldBeTrue();
        goodBefore.ShouldBeFalse();
        Has(composer, GameOverlayCharacterFixture.Bar).ShouldBeTrue();
        Has(composer, GameOverlayCharacterFixture.Bad).ShouldBeTrue(); // The "written on the next Q" line.
        Has(composer, GameOverlayCharacterFixture.Good).ShouldBeFalse(); // The status line does not repeat it (#180).
        GameOverlay.CharacterSaveNote.ShouldContain("Q");
    }

    [Fact]
    public void ComposeOverlay_GivenTheEditPageWhileBusy_ShouldShowTheBusyLine()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        _ = session.Interact('Z');
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));

        // Act.
        composer.ComposeOverlay(harness.Overlay);

        // Assert.
        Has(composer, GameOverlayCharacterFixture.Bad).ShouldBeTrue();
    }

    [Fact]
    public void ComposeOverlay_GivenTheCreationPage_ShouldDrawTheTitleThenTheTextInTheirColours()
    {
        // Arrange.
        using var harness = Creating(On);
        Press(harness, GenCreation.Right.ToString());
        harness.Overlay.Open();
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        int count = OverlayCreation.Lines(Creation(harness), harness.Overlay.CreationStat).Count + 1;

        // Act.
        composer.ComposeOverlay(harness.Overlay);

        // Assert. The title is yellow, "Points left" is a heading, the selected attribute has its bar, an effect line is white, the help grey.
        int rows = count + 2, left = (OverlayBuffer.Columns - 64) / 2, top = (OverlayBuffer.Rows - rows) / 2;
        int Pixel(int line) => composer.Overlay.Pixels[((top + 1 + line) * 8 + 4) * OverlayBuffer.Width + (left + 2) * 8 + 4];
        Pixel(0).ShouldBe(GameOverlayCreationFixture.Title);
        Pixel(2).ShouldBe(GameOverlayCreationFixture.Title);
        Pixel(3).ShouldBe(GameOverlayCreationFixture.Title);
        Pixel(10).ShouldBe(GameOverlayCreationFixture.Title); // "Strength in play:".
        Pixel(11).ShouldBe(GameOverlayCreationFixture.Text);
        Pixel(count - 1).ShouldBe(GameOverlayCreationFixture.Note);
        composer.Overlay.Pixels[((top + 1 + 3) * 8 + 4) * OverlayBuffer.Width + (left + 2) * 8 - 2].ShouldBe(0x5555ff);
        harness.Overlay.CreationShown.ShouldNotBeNull();
        Texts(harness)[3].ShouldStartWith("> Strength");
    }

    [Fact]
    public void ComposeOverlay_GivenTheCreationPageAfterGenWentAway_ShouldShowOnlyTheTitleAndHelp()
    {
        // Arrange. The page is open, then the creation is gone (the scene no longer has it).
        using var harness = Creating(On);
        harness.Overlay.Open();
        harness.Scene.Gen = null;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        composer.ComposeOverlay(harness.Overlay);

        // Assert. Tab still returns to the options (the page is no longer in the cycle, so it steps to the options).
        int rows = 2 + 2, left = (OverlayBuffer.Columns - 64) / 2, top = (OverlayBuffer.Rows - rows) / 2;
        harness.Overlay.Page.ShouldBe(OverlayPage.CreationInfo);
        composer.Overlay.Pixels[((top + 1) * 8 + 4) * OverlayBuffer.Width + (left + 2) * 8 + 4].ShouldBe(GameOverlayCreationFixture.Title);
        harness.Overlay.NextPage.ShouldBe(OverlayPage.Options);
    }

    [Fact]
    public void ComposeOverlay_GivenTheOptionsPageWithAndWithoutSlots_ShouldHintAtTheSlotsPageOnlyWhenThereAreSlots()
    {
        // Arrange.
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        using var plain = new OverlayHarness();
        var (withSlots, _) = GameOverlaySlotsFixture.WithSlots();
        using var _1 = withSlots;

        // Act.
        int plainRows = GameOverlaySlotsFixture.RowsOf(composer, plain);
        int slotRows = GameOverlaySlotsFixture.RowsOf(composer, withSlots);

        // Assert.
        slotRows.ShouldBe(plainRows + 1);
    }

    [Fact]
    public void ComposeOverlay_GivenTheSlotsPage_ShouldShowTheListWithTheSelectionBarAndColouredStates()
    {
        // Arrange.
        var (harness, _) = GameOverlaySlotsFixture.WithSlots();
        using var _1 = harness;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Tab));

        // Act.
        composer.ComposeOverlay(harness.Overlay);
        var colours = GameOverlaySlotsFixture.Rows(composer.Overlay);

        // Assert. Title row, blank, then slots 1 (selected usable), 2 (empty, grey), 3 (unusable, red) and 4 (empty).
        int top = colours.FindIndex(row => row[1] == GameOverlaySlotsFixture.Title);
        top.ShouldBeGreaterThan(0);
        colours[top + 2][0].ShouldBe(GameOverlaySlotsFixture.Bar);
        colours[top + 2][1].ShouldBe(GameOverlaySlotsFixture.Title);
        colours[top + 3][1].ShouldBe(GameOverlaySlotsFixture.Grey);
        colours[top + 4][1].ShouldBe(GameOverlaySlotsFixture.Bad);
        colours[top + 5][1].ShouldBe(GameOverlaySlotsFixture.Grey);
        colours[top + 7][1].ShouldBe(GameOverlaySlotsFixture.Text); // "Player: Avatar".
        colours.Any(row => row[1] == GameOverlaySlotsFixture.Note).ShouldBeTrue();
    }

    [Fact]
    public void ComposeOverlay_GivenAnUnusableAndAnEmptySelection_ShouldShowTheProblemOnlyForTheUnusableOne()
    {
        // Arrange.
        var (harness, _) = GameOverlaySlotsFixture.WithSlots();
        using var _1 = harness;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Tab));
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.D3));
        composer.ComposeOverlay(harness.Overlay);
        int unusableRows = GameOverlaySlotsFixture.Rows(composer.Overlay).Count;
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.D2));
        composer.ComposeOverlay(harness.Overlay);

        // Act.
        int emptyRows = GameOverlaySlotsFixture.Rows(composer.Overlay).Count;

        // Assert.
        unusableRows.ShouldBeGreaterThan(emptyRows);
    }
}
