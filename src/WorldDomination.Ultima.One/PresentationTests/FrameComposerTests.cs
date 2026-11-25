using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>
/// The composer on synthetic sessions. Solid glyphs ink every text cell and blank glyphs ink none, so each test
/// reads a few pixels that name the colour and the layer that drew them. The Windows comparison against the old
/// GDI path covered whole scenes; these tests keep the rules.
/// </summary>
public sealed class FrameComposerTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-presentation-");

    public void Dispose() => _scratch.Delete(recursive: true);

    [Fact]
    public void Compose_LauncherLoadingScreen_ShowsTheIndexedPixelsAndTheText()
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
    [InlineData(VideoAdapter.Cga, 2)]
    [InlineData(VideoAdapter.Ega, 1)]
    [InlineData(VideoAdapter.Tandy, 1)]
    public void Compose_GenMainMenu_DrawsTheBorderEdgeAndNotches(VideoAdapter adapter, int frameIndex)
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
    public void Compose_GenMainMenu_DrawsTheFirstMenuLineInItsColour()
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
    public void Compose_GenCharacterSelection_DrawsTheArrowCapsOverTheBorder()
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
    public void Compose_GenHandoff_ShowsTheLoadingFrameOnly()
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
    public void Compose_OutOverworld_PlacesTheViewTheStatusPanelAndTheCursor()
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
    public void Compose_OutOnCga_UsesTheCgaColourRoles()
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
    public void Compose_CursorPhase_ChangesTheCursorShape()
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
    public void Compose_OutInteractionWithFramedBox_ClearsTheBoxAndOutlinesItInTheFrameColour()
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
    public void Compose_SpaceLiftOffOverOut_ScrollsOutsLogRowsUp()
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
    public void Compose_SpaceFlight_DrawsTheSceneAndTheStatusReadouts()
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
    public void Compose_SpaceLoadError_ShowsTheMessageOnAClearedScreen()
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
    public void Compose_MondainArena_PaintsTheBorderTheBandsAndTheDialogFrame()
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
    public void Compose_MondainFlash_UsesTheFlashPalette()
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
    public void Compose_MondainLoadError_WrapsTheMessageAtColumn38()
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

    internal static OutSession Shuttle() => BoardShuttle();

    private static OutSession BoardShuttle()
    {
        // Town 9 stands at (126, 36). The parked shuttle (tile 17) is boarded with B.
        byte[] player = SyntheticScenes.Record(126, 36);
        SyntheticScenes.Word(player, 0x22, 25);
        SyntheticScenes.Word(player, 0x24, 2100);
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), 3001);
        SyntheticScenes.Word(player, 0xa2, 1);
        SyntheticScenes.Word(player, 0xb0, 123);
        SyntheticScenes.Word(player, 0xb2, 654);
        SyntheticScenes.Word(player, 0xc4, 17);
        SyntheticScenes.Word(player, 0xc6, 1);
        SyntheticScenes.Word(player, 0xc8, 126);
        SyntheticScenes.Word(player, 0xca, 36);
        var session = SyntheticScenes.Out(player);
        session.Interact('B').ShouldBeTrue();
        session.PendingSpaceDeparture.ShouldNotBeNull();
        return session;
    }

    internal static OutSession TimeMachine(int hits = 300, int food = 150) => BoardTimeMachine(hits, food);

    private static OutSession BoardTimeMachine(int hits = 300, int food = 150)
    {
        byte[] player = SyntheticScenes.Record(39, 39, hits: hits, food: food);
        for (int gem = 0; gem < 4; gem++)
        {
            SyntheticScenes.Word(player, 0x4c + 2 * gem, -1);
        }

        SyntheticScenes.Word(player, 0xc4, 18);
        SyntheticScenes.Word(player, 0xc6, 2);
        SyntheticScenes.Word(player, 0xc8, 39);
        SyntheticScenes.Word(player, 0xca, 39);
        var session = SyntheticScenes.Out(player);
        session.Interact('B').ShouldBeTrue();
        session.PendingMondainDeparture.ShouldNotBeNull();
        return session;
    }

    // DS:18c8 and DS:191c for location 41, the first landmark (a magic inscription).
    private static (int X, int Y) LandmarkPoint(int location) => location == 41 ? (0x24, 0x09) : throw new ArgumentOutOfRangeException(nameof(location));
}
