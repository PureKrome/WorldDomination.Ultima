using static WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests.FrameComposerGenCursorFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCreationFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

/// <summary>
/// <para>The GEN key-wait cursor (41d5) and the Yes echo (0d50) as the composer draws them.</para>
/// <para>More composer screens: OUT interaction cells and dungeon labels, SPACE scan, Ztats and front view.</para>
/// <para>The MONDAIN screens: Ztats pages, the open prompts, the ready lists and the defeat dialog.</para>
/// <para>
/// The composer on synthetic sessions. Solid glyphs ink every text cell and blank glyphs ink none, so each test
/// reads a few pixels that name the colour and the layer that drew them. The Windows comparison against the old
/// GDI path covered whole scenes; these tests keep the rules.
/// </para>
/// <para>The "Creation info" overlay page (enhancement 4, #175): availability by setting, what it shows at each step, and that GEN is untouched.</para>
/// </summary>
public sealed class ComposeTests : FrameComposerTestsBase
{
    [Theory]
    [InlineData(VideoAdapter.Ega, 11)]
    [InlineData(VideoAdapter.Cga, 3)]
    public void Compose_GivenAGenCursor_ShouldDrawTheShapeBitsInThePromptColourAtTheTextCursor(VideoAdapter adapter, int colour)
    {
        // Arrange. The menu prompt ends at column 25, row 18.
        var session = new LauncherSession(adapter);
        var scene = new FrameScene(session) { Gen = Session(adapter), GenText = new GenText(adapter), GenCursorShape = 0 };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert. Shape 0, DS:09fe: bit 0 is the left pixel of each row.
        var rows = GenCursor.Rows(0);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                int expected = (rows[y] >> x & 1) != 0 ? session.Palette[colour] : session.Palette[0];
                Pixel(composer, 25 * 8 + x, 18 * 8 + y).ShouldBe(expected, $"x {x} y {y}");
            }
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(GenCursor.BlankShape)]
    public void Compose_GivenABlankOrUndrawnGenCursorShape_ShouldShowNothing(int shape)
    {
        var session = new LauncherSession(VideoAdapter.Ega);
        var scene = new FrameScene(session) { Gen = Session(VideoAdapter.Ega), GenText = new GenText(VideoAdapter.Ega), GenCursorShape = shape };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());

        composer.Compose(scene);

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                Pixel(composer, 25 * 8 + x, 18 * 8 + y).ShouldBe(session.Palette[0]);
            }
        }
    }

    [Fact]
    public void Compose_GivenAGenNameBeingTyped_ShouldFollowTheTypedBytes()
    {
        // Arrange. The name prompt ends at column 19; two typed bytes move the cursor to column 21.
        var gen = Session(VideoAdapter.Ega);
        ToName(gen);
        gen.PressKey('Z');
        gen.PressKey('Q');
        var session = new LauncherSession(VideoAdapter.Ega);
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Ega), GenCursorShape = 0 };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert. Row 0 of shape 0 is 0x66: pixels 1, 2, 5 and 6.
        Pixel(composer, 21 * 8 + 1, 17 * 8).ShouldBe(session.Palette[11]);
        Pixel(composer, 21 * 8, 17 * 8).ShouldBe(session.Palette[0]);
        Pixel(composer, 19 * 8 + 1, 17 * 8).ShouldBe(session.Palette[0]);
    }

    [Fact]
    public void Compose_GivenAGenEcho_ShouldPrintYesAfterThePromptAndHideTheCursor()
    {
        // Arrange.
        var gen = Session(VideoAdapter.Ega);
        ToName(gen);
        foreach (char key in "Z\r")
        {
            gen.PressKey(key);
        }

        var session = new LauncherSession(VideoAdapter.Ega);
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Ega), GenCursorShape = 0 };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act.
        composer.Compose(scene);
        int cursorOnly = Pixel(composer, 30 * 8 + 3, 22 * 8 + 3);
        scene.GenEcho = true;
        composer.Compose(scene);

        // Assert. Row 3 of shape 0 is 0x66, so pixel 3 is dark; the solid glyphs of "Yes" light all of columns 30 to 32.
        cursorOnly.ShouldBe(session.Palette[0]);
        Pixel(composer, 30 * 8 + 3, 22 * 8 + 3).ShouldBe(session.Palette[11]);
        Pixel(composer, 32 * 8 + 7, 22 * 8 + 7).ShouldBe(session.Palette[11]);
    }

    [Fact]
    public void Compose_GivenOutZtats_ShouldClearTheViewAndPlaceEachCell()
    {
        // Arrange. Z shows the statistics as text cells; bfe6 and b9e2 clear the view first.
        var session = new LauncherSession(VideoAdapter.Ega);
        var outSession = SyntheticScenes.Out(SyntheticScenes.Record(0, 1));
        outSession.Interact('Z').ShouldBeTrue();
        outSession.InteractionCells.Count.ShouldBeGreaterThan(0);
        outSession.InteractionFramesBox.ShouldBeFalse();
        var scene = Scene(session, VideoAdapter.Ega, outSession);
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var cell = outSession.InteractionCells.First(c => c.Text.Trim().Length > 0 && c.Text is not ("►" or "◄"));
        int first = cell.Text.Length - cell.Text.TrimStart().Length;

        // Act.
        composer.Compose(scene);

        // Assert.
        var pixels = composer.Buffer.Pixels;
        pixels[9 * PixelBuffer.Width + 9 + 3].ShouldBe(session.Palette[0]);
        int expected = cell.Color switch
        {
            OutTextColor.Readied => session.Palette[0xc],
            OutTextColor.Normal => session.Palette[0xb],
            _ => session.Palette[^1]
        };
        pixels[cell.Row * 8 * PixelBuffer.Width + (cell.Column + first) * 8].ShouldBe(expected);
    }

    [Fact]
    public void Compose_GivenMondainZtats_ShouldShowTheRunsThePromptAndTheCursor()
    {
        // Arrange.
        var (session, scene, encounter) = Arena();
        encounter.Ztats();
        var stats = encounter.Stats.ShouldNotBeNull();
        scene.MondainStats = stats;
        scene.MondainStatsPage = 0;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var run = stats.Pages[0].Runs.First(r => r.Text.Trim().Length > 0);
        int first = run.Text.Length - run.Text.TrimStart().Length;
        var cursor = scene.MondainCursorCell().ShouldNotBeNull();

        // Act.
        composer.Compose(scene);

        // Assert. 478e redraws the bottom band and the caps; the prompt takes row 24; the cursor follows its text.
        var pixels = composer.Buffer.Pixels;
        pixels[run.Row * 8 * PixelBuffer.Width + (run.Column + first) * 8].ShouldNotBe(session.Palette[0]);
        cursor.Row.ShouldBe(24);
        cursor.Column.ShouldBe(1 + Math.Min(stats.Prompt.Length, 30));
        pixels[24 * 8 * PixelBuffer.Width + 1 * 8].ShouldBe(session.Palette[MondainColours.Text(Adapter)]);
    }

    [Fact]
    public void Compose_GivenTheLauncherLoadingScreen_ShouldShowTheIndexedPixelsAndTheText()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var scene = new FrameScene(session);
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var text = session.Text.First(line => line.Value.Trim().Length > 0);
        int first = text.Value.Length - text.Value.TrimStart().Length;

        // Act.
        composer.Compose(scene);

        // Assert. A pixel outside the text is the session's index through the palette; a text cell takes its colour.
        var pixels = composer.Buffer.Pixels;
        pixels[PixelBuffer.Width * 190 + 2].ShouldBe(session.Palette[session.Pixels[PixelBuffer.Width * 190 + 2]]);
        pixels[text.Row * 8 * PixelBuffer.Width + (text.Column + first) * 8].ShouldBe(session.Palette[text.Color]);
    }

    [Theory]
    [InlineData(MondainPromptKind.Attack)]
    [InlineData(MondainPromptKind.Cast)]
    [InlineData(MondainPromptKind.Ready)]
    public void Compose_GivenAMondainPrompt_ShouldReplaceTheNewestLogLineAndMoveTheCursor(MondainPromptKind kind)
    {
        // Arrange.
        var (session, scene, encounter) = Arena();
        scene.MondainPrompt = kind;
        string prompt = kind switch
        {
            MondainPromptKind.Attack => encounter.AttackPrompt,
            MondainPromptKind.Cast => encounter.CastPrompt,
            _ => encounter.ReadyPromptFor(null)
        };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        int row = 21 + encounter.Log.Count - 1;
        int first = prompt.Length - prompt.TrimStart().Length;

        // Act.
        composer.Compose(scene);

        // Assert. 3c7c leaves the prompt on the last log row; 4aa5 puts the cursor after it.
        composer.Buffer.Pixels[row * 8 * PixelBuffer.Width + (1 + first) * 8].ShouldBe(session.Palette[MondainColours.Text(Adapter)]);
        scene.MondainCursorCell().ShouldBe((1 + Math.Min(prompt.Length, 30), 24));
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, 2)]
    [InlineData(VideoAdapter.Ega, 1)]
    [InlineData(VideoAdapter.Tandy, 1)]
    public void Compose_GivenTheGenMainMenu_ShouldDrawTheBorderEdgeAndNotches(VideoAdapter adapter, int frameIndex)
    {
        // Arrange.
        var session = new LauncherSession(adapter);
        var gen = SyntheticScenes.Gen(adapter, _scratch);
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(adapter) };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());
        var palette = session.Palette;

        // Act.
        composer.Compose(scene);

        // Assert. 05b2: bars in the frame colour, a 1-pixel edge inside them, black notches at all four corners.
        var pixels = composer.Buffer.Pixels;
        int At(int x, int y) => pixels[y * PixelBuffer.Width + x];
        At(100, 3).ShouldBe(palette[frameIndex]);
        At(3, 100).ShouldBe(palette[frameIndex]);
        At(316, 100).ShouldBe(palette[frameIndex]);
        At(100, 195).ShouldBe(palette[frameIndex]);
        At(7, 100).ShouldBe(palette[^1]);
        At(312, 100).ShouldBe(palette[^1]);
        At(100, 7).ShouldBe(palette[^1]);
        At(100, 192).ShouldBe(palette[^1]);
        At(160, 100).ShouldBe(palette[0]);
        At(0, 0).ShouldBe(palette[0]);
        At(319, 0).ShouldBe(palette[0]);
        At(0, 199).ShouldBe(palette[0]);
        At(319, 199).ShouldBe(palette[0]);
    }

    [Fact]
    public void Compose_GivenAnOutDungeon_ShouldShowTheLevelAndFacingLabels()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var outSession = SyntheticScenes.Out(record);
        outSession.EnterDungeon();
        var scene = Scene(session, VideoAdapter.Ega, outSession);
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert. The level label sits at column 16, row 0 and the facing at column 17, row 19, in the text colour.
        string level = outSession.DungeonLevelLabel.ShouldNotBeNull();
        string facing = outSession.DungeonFacingLabel.ShouldNotBeNull();
        int levelAt = level.Length - level.TrimStart().Length, facingAt = facing.Length - facing.TrimStart().Length;
        var pixels = composer.Buffer.Pixels;
        pixels[(16 + levelAt) * 8 + 1].ShouldBe(session.Palette[0xb]);
        pixels[19 * 8 * PixelBuffer.Width + (17 + facingAt) * 8 + 1].ShouldBe(session.Palette[0xb]);
    }

    [Fact]
    public void Compose_GivenTheMondainReadyList_ShouldClearTheArenaAndTitleTheList()
    {
        // Arrange.
        var (session, scene, encounter) = Arena();
        scene.MondainPrompt = MondainPromptKind.Ready;
        scene.MondainEquipment = MondainEquipment.Weapon;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        string title = encounter.ReadyTitle;
        int first = title.Length - title.TrimStart().Length;

        // Act.
        composer.Compose(scene);

        // Assert. 418a clears (8,8)-(311,151) and draws " Ready " between the caps at columns 16 and 24.
        var pixels = composer.Buffer.Pixels;
        pixels[100 * PixelBuffer.Width + 200].ShouldBe(session.Palette[0]);
        pixels[(17 + first) * 8].ShouldBe(session.Palette[MondainColours.Text(Adapter)]);
        scene.MondainCursorCell().ShouldBe((15, 24));
    }

    [Fact]
    public void Compose_GivenASpaceScan_ShouldShowTheTitleAndTheHostPrompt()
    {
        // Arrange.
        var (session, space, scene) = Flying('I');
        space.ShowingScan.ShouldBeTrue();
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var (column, row, _) = space.ScanTitle;

        // Act.
        composer.Compose(scene);

        // Assert.
        int normal = session.Palette[SpacePalette.Index(VideoAdapter.Ega, SpaceTextColor.Normal)];
        composer.Buffer.Pixels[row * 8 * PixelBuffer.Width + column * 8].ShouldBe(normal);
        composer.Buffer.Pixels[17 * 8 * PixelBuffer.Width + 1 * 8].ShouldBe(normal);
    }

    [Fact]
    public void Compose_GivenTheGenMainMenu_ShouldDrawTheFirstMenuLineInItsColour()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var genText = new GenText(VideoAdapter.Ega);
        var scene = new FrameScene(session) { Gen = gen, GenText = genText };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var line = genText.Lines(gen).First(l => l.Value.Trim().Length > 0);
        int first = line.Value.Length - line.Value.TrimStart().Length;

        // Act.
        composer.Compose(scene);

        // Assert.
        composer.Buffer.Pixels[line.Row * 8 * PixelBuffer.Width + (line.Column + first) * 8].ShouldBe(session.Palette[line.Color]);
    }

    [Fact]
    public void Compose_GivenSpaceZtats_ShouldShowTheStatsCellsAndPrompt()
    {
        // Arrange.
        var (session, space, scene) = Flying('Z');
        space.ShowingStats.ShouldBeTrue();
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var cell = space.StatsCells.First(c => c.Text.Trim().Length > 0);
        int first = cell.Text.Length - cell.Text.TrimStart().Length;
        var (column, row, prompt) = space.StatsPrompt;

        // Act.
        composer.Compose(scene);

        // Assert.
        var pixels = composer.Buffer.Pixels;
        pixels[cell.Row * 8 * PixelBuffer.Width + (cell.Column + first) * 8].ShouldBe(session.Palette[space.ColorIndex(cell.Color)]);
        prompt.Trim().ShouldNotBeEmpty();
        pixels[row * 8 * PixelBuffer.Width + (column + prompt.Length - prompt.TrimStart().Length) * 8]
            .ShouldBe(session.Palette[SpacePalette.Index(VideoAdapter.Ega, SpaceTextColor.Normal)]);
    }

    [Fact]
    public void Compose_GivenTheMondainIntro_ShouldKeepOutsViewAroundTheDialogBox()
    {
        // Arrange. 1de6 runs before the first arena draw, so OUT's view stays visible outside the cleared dialog box.
        var (session, scene, encounter) = Arena();
        var intro = new MondainIntro(Adapter);
        scene.MondainIntro = intro;
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        scene.Out.ShouldNotBeNull().DrawView(view);
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());
        var (clearLeft, clearTop, _, _) = intro.Page!.Clear;

        // Act.
        composer.Compose(scene);

        // Assert. The corner of the view shows OUT's pixels; the box interior is colour 0.
        var pixels = composer.Buffer.Pixels;
        pixels[8 * PixelBuffer.Width + 8].ShouldBe(session.Palette[view[0]]);
        pixels[clearTop * PixelBuffer.Width + clearLeft].ShouldBe(session.Palette[0]);
        encounter.ShouldNotBeNull();
    }

    [Fact]
    public void Compose_GivenGenCharacterSelection_ShouldDrawTheArrowCapsOverTheBorder()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        gen.PressKey('B');
        var genText = new GenText(VideoAdapter.Ega);
        var scene = new FrameScene(session) { Gen = gen, GenText = genText };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());
        var cap = genText.Caps(gen).First(c => c.PointsRight);

        // Act.
        composer.Compose(scene);

        // Assert. 387e: the glyph's left column is in the border colour (ROM glyph 10h starts at bit 0x80 on row 0), and
        // the edge line runs from the cell's top-left to its right-middle in the edge colour.
        int x = cap.Column * 8, y = cap.Row * 8;
        composer.Buffer.Pixels[(y + 3) * PixelBuffer.Width + x + 7].ShouldBe(session.Palette[^1]);
        composer.Buffer.Pixels[(y + 1) * PixelBuffer.Width + x].ShouldBe(session.Palette[1]);
    }

    [Fact]
    public void Compose_GivenTheSpaceFrontView_ShouldShowTheFrontControlsLine()
    {
        // Arrange.
        var (session, space, scene) = Flying('V');
        space.IsFrontView.ShouldBeTrue();
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert. Host line on row 18 (the map view prints a shorter one).
        composer.Buffer.Pixels[18 * 8 * PixelBuffer.Width + 1 * 8]
            .ShouldBe(session.Palette[SpacePalette.Index(VideoAdapter.Ega, SpaceTextColor.Normal)]);
    }

    [Fact]
    public void Compose_GivenMondainDefeat_ShouldShowTheDefeatDialog()
    {
        // Arrange. One hit point and noisy arena assets: a seeded mix of commands ends the encounter in a burn or a blow.
        var (session, scene, encounter) = Arena(hits: 1, noise: true);
        var rnd = new Random(35);
        for (int i = 0; i < 3000 && encounter.Outcome is null; i++)
        {
            _ = rnd.Next(7) switch
            {
                0 => encounter.Move(OutDirection.North),
                1 => encounter.Move(OutDirection.South),
                2 => encounter.Move(OutDirection.East),
                3 => encounter.Move(OutDirection.West),
                4 => encounter.Attack(OutDirection.East),
                5 => encounter.Get(),
                _ => encounter.Pass()
            };
        }

        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var (left, top, right, bottom) = encounter.DefeatDialog.Frame;

        // Act.
        composer.Compose(scene);

        // Assert. The frame outline is in the frame colour and no cursor is shown.
        var pixels = composer.Buffer.Pixels;
        pixels[top * PixelBuffer.Width + left].ShouldBe(session.Palette[MondainColours.Frame(Adapter)]);
        pixels[bottom * PixelBuffer.Width + right].ShouldBe(session.Palette[MondainColours.Frame(Adapter)]);
        scene.MondainCursorCell().ShouldBeNull();
    }

    [Fact]
    public void Compose_GivenAGenHandoff_ShouldShowTheLoadingFrameOnly()
    {
        // Arrange. GEN 1643 clears the screen and 3ad7 draws the frame before OUT starts.
        var session = new LauncherSession(VideoAdapter.Ega);
        byte[] record = SyntheticScenes.Record(0, 1);
        var gen = new GenSession(new GenHandoff(VideoAdapter.Ega, null), n => n == 4 ? SaveSlot.Read(record) : default);
        gen.PressKey('B');
        gen.PressKey('4');
        gen.Screen.ShouldBe(GenScreen.OutHandoff);
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Ega) };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert. The 3ad7 bars take the frame colour and the status split is a bright line under the message area.
        var pixels = composer.Buffer.Pixels;
        pixels[3 * PixelBuffer.Width + 100].ShouldBe(session.Palette[1]);
        pixels[8 * PixelBuffer.Width + 100].ShouldBe(session.Palette[0]);
        pixels[180 * PixelBuffer.Width + 0xf1].ShouldBe(session.Palette[^1]);
    }

    [Fact]
    public void Compose_GivenTheOutOverworld_ShouldPlaceTheViewTheStatusPanelAndTheCursor()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var outSession = SyntheticScenes.Out(SyntheticScenes.Record(0, 1, hits: 50));
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Ega), Out = outSession };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var palette = session.Palette;
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        outSession.DrawView(view);

        // Act.
        composer.Compose(scene);

        // Assert.
        var pixels = composer.Buffer.Pixels;
        int At(int x, int y) => pixels[y * PixelBuffer.Width + x];

        // The 304 x 144 view starts at (8, 8); the border frames it.
        At(8, 8).ShouldBe(palette[view[0]]);
        At(8 + 303, 8 + 143).ShouldBe(palette[view[^1]]);
        At(100, 3).ShouldBe(palette[1]);

        // The first status row: the label in the text colour at column 31, hit points below 100 in the warning colour.
        At(31 * 8, 21 * 8).ShouldBe(palette[0xb]);
        At(39 * 8, 21 * 8).ShouldBe(palette[0xc]);
        At(39 * 8, 22 * 8).ShouldBe(palette[0xb]);

        // c655: the cursor cell takes the shape of phase 0, set bits in the text colour and the rest in colour 0.
        var (column, row) = outSession.CursorCell.ShouldNotBeNull();
        var shape = outSession.CursorRows(0);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                At(column * 8 + x, row * 8 + y).ShouldBe((shape[y] >> x & 1) != 0 ? palette[0xb] : palette[0]);
            }
        }
    }

    [Fact]
    public void Compose_GivenOutOnCga_ShouldUseTheCgaColourRoles()
    {
        // Arrange. b2ae: text colour DS:3a76 is palette index 3 on CGA and 0xb elsewhere; the frame is index 2 and 1.
        var session = new LauncherSession(VideoAdapter.Cga);
        var gen = SyntheticScenes.Gen(VideoAdapter.Cga, _scratch);
        var outSession = SyntheticScenes.Out(SyntheticScenes.Record(0, 1));
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Cga), Out = outSession };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert.
        var pixels = composer.Buffer.Pixels;
        pixels[3 * PixelBuffer.Width + 100].ShouldBe(session.Palette[2]);
        pixels[21 * 8 * PixelBuffer.Width + 31 * 8].ShouldBe(session.Palette[3]);
    }

    [Fact]
    public void Compose_GivenADifferentCursorPhase_ShouldChangeTheCursorShape()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var outSession = SyntheticScenes.Out(SyntheticScenes.Record(0, 1));
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Ega), Out = outSession };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());
        var (column, row) = outSession.CursorCell.ShouldNotBeNull();

        // Act.
        scene.OutCursorPhase = 3;
        composer.Compose(scene);

        // Assert.
        var shape = outSession.CursorRows(3);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                composer.Buffer.Pixels[(row * 8 + y) * PixelBuffer.Width + column * 8 + x]
                    .ShouldBe((shape[y] >> x & 1) != 0 ? session.Palette[0xb] : session.Palette[0]);
            }
        }
    }

    [Fact]
    public void Compose_GivenAnOutInteractionWithAFramedBox_ShouldClearTheBoxAndOutlineItInTheFrameColour()
    {
        // Arrange. A landmark inscription (4ea2) clears x 31 to 287, y 23 to 127 and frames x 34 to 284, y 26 to 124.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var (x, y) = LandmarkPoint(41);
        var outSession = SyntheticScenes.Out(SyntheticScenes.Record(x, y));
        _ = outSession.Enter();
        outSession.InteractionFramesBox.ShouldBeTrue();
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Ega), Out = outSession };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());
        var palette = session.Palette;

        // Act.
        composer.Compose(scene);

        // Assert.
        var pixels = composer.Buffer.Pixels;
        int At(int px, int py) => pixels[py * PixelBuffer.Width + px];
        At(31, 23).ShouldBe(palette[0]);
        At(287, 127).ShouldBe(palette[0]);
        At(34, 26).ShouldBe(palette[1]);
        At(284, 26).ShouldBe(palette[1]);
        At(34, 124).ShouldBe(palette[1]);
        At(284, 124).ShouldBe(palette[1]);
        At(100, 26).ShouldBe(palette[1]);
        At(100, 27).ShouldBe(palette[0]);
    }

    [Fact]
    public void Compose_GivenSpaceLiftOffOverOut_ShouldScrollOutsLogRowsUp()
    {
        // Arrange. 3ade keeps OUT's frame under the countdown; each printed line scrolls the log window up one row.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var outSession = BoardShuttle();
        var liftOff = new SpaceLiftOff();
        var scene = new FrameScene(session)
        {
            Gen = gen,
            GenText = new GenText(VideoAdapter.Ega),
            Out = outSession,
            SpaceLiftOff = liftOff
        };
        outSession.Notice(new string('x', 29));
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        int normal = session.Palette[0xb];
        scene.ShowsSpaceLiftOffOverOut.ShouldBeTrue();
        scene.ShowsSpaceView.ShouldBeFalse();
        int Inked(int logRow) => composer.Buffer.Pixels[(21 + logRow) * 8 * PixelBuffer.Width + 20 * 8 + 2];

        // Act. The first frame captures OUT's four log rows; the notice sits on exactly one of them.
        composer.Compose(scene);
        int[] before = [.. Enumerable.Range(0, 4).Select(Inked)];
        liftOff.Step(() => 0);
        composer.Compose(scene);
        int[] after = [.. Enumerable.Range(0, 4).Select(Inked)];

        // Assert. The inked row moves to the screen row whose background source is that captured row.
        before.Count(pixel => pixel == normal).ShouldBe(1);
        int captured = Array.IndexOf(before, normal);
        int shown = liftOff.BackgroundRows.ToList().IndexOf(captured);
        shown.ShouldBeGreaterThanOrEqualTo(0);
        after[shown].ShouldBe(normal);
        after.Count(pixel => pixel == normal).ShouldBe(1);
    }

    [Fact]
    public void Compose_GivenSpaceFlight_ShouldDrawTheSceneAndTheStatusReadouts()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var outSession = BoardShuttle();
        var departure = outSession.PendingSpaceDeparture.ShouldNotBeNull();
        var space = SpaceFlightSession.Start(
            departure,
            () => SpaceAssets.Load(VideoAdapter.Ega, (_, size) => new byte[size]),
            out _).ShouldNotBeNull();
        _ = space.BeginPoll(() => 0);
        var scene = new FrameScene(session) { Gen = gen, GenText = new GenText(VideoAdapter.Ega), Out = outSession, Space = space };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var indices = new byte[SpaceFlightSession.PixelCount];
        space.CopyPixels(indices);
        var cell = space.StatusCells.First(c => c.Text.Trim().Length > 0);
        int first = cell.Text.Length - cell.Text.TrimStart().Length;

        // Act.
        composer.Compose(scene);

        // Assert. The flight frame replaces the OUT frame and its border.
        scene.ShowsSpaceView.ShouldBeTrue();
        var pixels = composer.Buffer.Pixels;
        pixels[5 * PixelBuffer.Width + 100].ShouldBe(session.Palette[indices[5 * PixelBuffer.Width + 100]]);
        pixels[cell.Row * 8 * PixelBuffer.Width + (cell.Column + first) * 8].ShouldBe(session.Palette[space.ColorIndex(cell.Color)]);
    }

    [Fact]
    public void Compose_GivenASpaceLoadError_ShouldShowTheMessageOnAClearedScreen()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var scene = new FrameScene(session)
        {
            Gen = gen,
            GenText = new GenText(VideoAdapter.Ega),
            Out = BoardShuttle(),
            SpaceLoadError = "broken"
        };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert. Row 1, column 1 starts the first message line in the SPACE text colour; the border is gone.
        scene.ShowsSpaceView.ShouldBeTrue();
        composer.Buffer.Pixels[1 * 8 * PixelBuffer.Width + 1 * 8].ShouldBe(session.Palette[SpacePalette.Index(VideoAdapter.Ega, SpaceTextColor.Normal)]);
        composer.Buffer.Pixels[3 * PixelBuffer.Width + 100].ShouldBe(session.Palette[0]);
    }

    [Fact]
    public void Compose_GivenTheMondainArena_ShouldPaintTheBorderTheBandsAndTheDialogFrame()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var outSession = BoardTimeMachine();
        var departure = outSession.PendingMondainDeparture.ShouldNotBeNull();
        var assets = MondainAssets.Load(VideoAdapter.Ega, (_, limit) => new byte[limit]);
        var encounter = MondainSession.StartAt(departure, assets.Arena, DateTimeOffset.UnixEpoch);
        var intro = new MondainIntro(VideoAdapter.Ega);
        var scene = new FrameScene(session)
        {
            Gen = gen,
            GenText = new GenText(VideoAdapter.Ega),
            Out = outSession,
            Mondain = encounter,
            MondainAssets = assets,
            MondainAdapter = VideoAdapter.Ega,
            MondainIntro = intro
        };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());
        var palette = session.Palette;
        var (left, top, right, bottom) = intro.Page!.Frame;
        var (clearLeft, clearTop, _, _) = intro.Page.Clear;

        // Act.
        composer.Compose(scene);

        // Assert. 3ad7's border stays; the dialog box clears its area and draws a 1-pixel frame in the frame colour.
        var pixels = composer.Buffer.Pixels;
        int At(int x, int y) => pixels[y * PixelBuffer.Width + x];
        At(100, 3).ShouldBe(palette[MondainColours.Frame(VideoAdapter.Ega)]);
        At(left, top).ShouldBe(palette[MondainColours.Frame(VideoAdapter.Ega)]);
        At(right, bottom).ShouldBe(palette[MondainColours.Frame(VideoAdapter.Ega)]);
        At(clearLeft, clearTop).ShouldBe(palette[0]);
        scene.MondainCursorCell().ShouldNotBeNull();
    }

    [Fact]
    public void Compose_GivenAMondainFlash_ShouldUseTheFlashPalette()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var outSession = BoardTimeMachine();
        var departure = outSession.PendingMondainDeparture.ShouldNotBeNull();
        var assets = MondainAssets.Load(VideoAdapter.Ega, (_, limit) => new byte[limit]);
        var encounter = MondainSession.StartAt(departure, assets.Arena, DateTimeOffset.UnixEpoch);
        var scene = new FrameScene(session)
        {
            Gen = gen,
            GenText = new GenText(VideoAdapter.Ega),
            Out = outSession,
            Mondain = encounter,
            MondainAssets = assets,
            MondainAdapter = VideoAdapter.Ega,
            MondainFlashing = true
        };
        var composer = new FrameComposer(new SyntheticScenes.BlankGlyphs());

        // Act.
        composer.Compose(scene);

        // Assert. 4031: the frame colour at the bars is read from the flash palette, colour 0 clears the screen.
        var flash = encounter.FlashPalette(VideoAdapter.Ega);
        composer.Buffer.Pixels[3 * PixelBuffer.Width + 100].ShouldBe(flash[MondainColours.Frame(VideoAdapter.Ega)]);
        composer.Buffer.Pixels[100 * PixelBuffer.Width + 160].ShouldBe(flash[0]);
    }

    [Fact]
    public void Compose_GivenAMondainLoadError_ShouldWrapTheMessageAtColumn38()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega);
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        var scene = new FrameScene(session)
        {
            Gen = gen,
            GenText = new GenText(VideoAdapter.Ega),
            Out = BoardTimeMachine(),
            MondainLoadError = new string('e', 40),
            MondainAdapter = VideoAdapter.Ega
        };
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        int ink = session.Palette[MondainColours.Text(VideoAdapter.Ega)];

        // Act.
        composer.Compose(scene);

        // Assert. Row 1 holds the heading; the message wraps from row 3 after 38 characters.
        var pixels = composer.Buffer.Pixels;
        pixels[1 * 8 * PixelBuffer.Width + 1 * 8].ShouldBe(ink);
        pixels[3 * 8 * PixelBuffer.Width + 38 * 8].ShouldBe(ink);
        pixels[4 * 8 * PixelBuffer.Width + 1 * 8].ShouldBe(ink);
        pixels[4 * 8 * PixelBuffer.Width + 3 * 8].ShouldBe(session.Palette[0]);
    }

    [Fact]
    public void Compose_GivenCreationScreens_ShouldBeIdenticalWithTheSettingOnOrOffAndAfterTheOverlayWasOpened()
    {
        // Arrange. The same keys on two sessions; the faithful frame depends only on GEN's state.
        using var off = Creating(null);
        using var on = Creating(On);
        var composerOff = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var composerOn = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act and assert. Each step: allocation, race, sex, class, name, confirmation.
        string rest = new string(GenCreation.Right, 14) + GenCreation.Down + new string(GenCreation.Right, 15) + " ";
        foreach (string keys in new[] { string.Empty, GenCreation.Right.ToString(), rest, "c", "a", "b", "Ann\r" })
        {
            Press(off, keys);
            Press(on, keys);
            composerOff.Compose(off.Scene);
            composerOn.Compose(on.Scene);
            composerOn.Buffer.Pixels.ToArray().ShouldBe(composerOff.Buffer.Pixels.ToArray(), $"after {keys}");
        }

        on.Overlay.Open();
        on.Overlay.PressKey(K(HostKey.Escape));
        composerOn.Compose(on.Scene);
        composerOn.Buffer.Pixels.ToArray().ShouldBe(composerOff.Buffer.Pixels.ToArray());
    }
}
