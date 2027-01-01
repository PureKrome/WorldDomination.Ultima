namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

internal static class FrameComposerGenCursorFixture
{
    internal static GenSession Session(VideoAdapter adapter) => new(new(adapter, null), _ => default);

    internal static int Pixel(FrameComposer composer, int x, int y) => composer.Buffer.Pixels[y * PixelBuffer.Width + x];

    internal static void ToName(GenSession gen)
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
