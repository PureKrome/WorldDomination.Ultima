using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The GEN key-wait cursor (41d5) and the Yes echo (0d50) as the composer draws them.</summary>
public sealed class FrameComposerGenCursorTests
{
    private static GenSession Session(VideoAdapter adapter) => new(new(adapter, null), _ => default);

    private static int Pixel(FrameComposer composer, int x, int y) => composer.Buffer.Pixels[y * PixelBuffer.Width + x];

    [Theory]
    [InlineData(VideoAdapter.Ega, 11)]
    [InlineData(VideoAdapter.Cga, 3)]
    public void Compose_GenCursor_DrawsTheShapeBitsInThePromptColourAtTheTextCursor(VideoAdapter adapter, int colour)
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
    public void Compose_GenCursor_BlankOrUndrawnShapesShowNothing(int shape)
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
    public void Compose_GenCursor_ANameFollowsTheTypedBytes()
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
    public void Compose_GenEcho_PrintsYesAfterThePromptAndHidesTheCursor()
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

    private static void ToName(GenSession gen)
    {
        gen.PressKey('A');
        for (int i = 0; i < 15; i++)
        {
            gen.PressKey(GenCreation.Right);
        }

        gen.PressKey(GenCreation.Down);
        for (int i = 0; i < 15; i++)
        {
            gen.PressKey(GenCreation.Right);
        }

        foreach (char key in " aaa")
        {
            gen.PressKey(key);
        }
    }
}
