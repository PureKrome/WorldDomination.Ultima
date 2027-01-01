namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests;

internal static class MondainFrameFixture
{
    internal const int Black = 0, Frame = 1, Bright = 2, Dirt = 9;

    internal static int[] Painted()
    {
        var screen = new int[MondainFrame.Width * 200];
        GenBorder.Paint(screen, Frame, Bright, Black);
        return screen;
    }

    internal static int At(int[] screen, int x, int y) => screen[y * MondainFrame.Width + x];
}
