using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>More composer screens: OUT interaction cells and dungeon labels, SPACE scan, Ztats and front view.</summary>
public sealed class FrameComposerScreenTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-presentation-screens-");

    public void Dispose() => _scratch.Delete(recursive: true);

    [Fact]
    public void Compose_OutZtats_ClearsTheViewAndPlacesEachCell()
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
    public void Compose_OutDungeon_ShowsTheLevelAndFacingLabels()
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
    public void Compose_SpaceScan_ShowsTheTitleAndTheHostPrompt()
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
    public void Compose_SpaceZtats_ShowsTheStatsCellsAndPrompt()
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
    public void Compose_SpaceFrontView_ShowsTheFrontControlsLine()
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

    private (LauncherSession Session, SpaceFlightSession Space, FrameScene Scene) Flying(char key)
    {
        var session = new LauncherSession(VideoAdapter.Ega);
        var outSession = FrameComposerTests.Shuttle();
        var space = SpaceFlightSession.Start(
            outSession.PendingSpaceDeparture.ShouldNotBeNull(),
            () => SpaceAssets.Load(VideoAdapter.Ega, (_, size) => new byte[size]),
            out _).ShouldNotBeNull();
        _ = space.BeginPoll(() => 0);
        _ = space.FinishPoll();
        _ = space.BeginPoll(() => (byte)key);
        _ = space.FinishPoll();
        var scene = Scene(session, VideoAdapter.Ega, outSession);
        scene.Space = space;
        return (session, space, scene);
    }

    private FrameScene Scene(LauncherSession session, VideoAdapter adapter, OutSession outSession) =>
        new(session) { Gen = SyntheticScenes.Gen(adapter, _scratch), GenText = new GenText(adapter), Out = outSession };
}
