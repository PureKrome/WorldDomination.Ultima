namespace WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests;

internal static class DungeonMapArtFixture
{
    internal sealed class Canvas(int side)
    {
        public int[] Pixels { get; } = new int[side * side];

        public void Fill(int x, int y, int width, int height, int color)
        {
            for (int row = y; row < y + height; row++)
            {
                for (int column = x; column < x + width; column++)
                {
                    Pixels[(row * side) + column] = color;
                }
            }
        }

        public int Count(int color) => Pixels.Count(p => p == color);
    }
}
