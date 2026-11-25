using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The MONDAIN screens: Ztats pages, the open prompts, the ready lists and the defeat dialog.</summary>
public sealed class FrameComposerMondainTests : IDisposable
{
    private const VideoAdapter Adapter = VideoAdapter.Ega;
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-presentation-mondain-");

    public void Dispose() => _scratch.Delete(recursive: true);

    [Fact]
    public void Compose_MondainZtats_ShowsTheRunsThePromptAndTheCursor()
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

    [Theory]
    [InlineData(MondainPromptKind.Attack)]
    [InlineData(MondainPromptKind.Cast)]
    [InlineData(MondainPromptKind.Ready)]
    public void Compose_MondainPrompt_ReplacesTheNewestLogLineAndMovesTheCursor(MondainPromptKind kind)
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

    [Fact]
    public void Compose_MondainReadyList_ClearsTheArenaAndTitlesTheList()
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
    public void Compose_MondainIntro_KeepsOutsViewAroundTheDialogBox()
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
    public void Compose_MondainDefeat_ShowsTheDefeatDialog()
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

    private (LauncherSession Session, FrameScene Scene, MondainSession Encounter) Arena(int hits = 300, bool noise = false)
    {
        var session = new LauncherSession(Adapter);
        var outSession = FrameComposerTests.TimeMachine(hits);
        var assets = MondainAssets.Load(Adapter, (name, limit) =>
        {
            var bytes = new byte[limit];
            if (noise)
            {
                new Random(name.Length * 7 + (int)Adapter).NextBytes(bytes);
            }

            return bytes;
        });
        var encounter = MondainSession.StartAt(outSession.PendingMondainDeparture.ShouldNotBeNull(), assets.Arena, DateTimeOffset.UnixEpoch);
        var scene = new FrameScene(session)
        {
            Gen = SyntheticScenes.Gen(Adapter, _scratch),
            GenText = new GenText(Adapter),
            Out = outSession,
            Mondain = encounter,
            MondainAssets = assets,
            MondainAdapter = Adapter
        };
        return (session, scene, encounter);
    }
}
