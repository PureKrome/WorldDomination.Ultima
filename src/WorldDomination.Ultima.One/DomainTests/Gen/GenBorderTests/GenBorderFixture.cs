namespace WorldDomination.Ultima.One.DomainTests.Gen.GenBorderTests;

internal static class GenBorderFixture
{
    internal const int Black = 0, Frame = 1, Bright = 2;

    internal static int At(int[] screen, int x, int y) => screen[y * GenBorder.Width + x];
}
