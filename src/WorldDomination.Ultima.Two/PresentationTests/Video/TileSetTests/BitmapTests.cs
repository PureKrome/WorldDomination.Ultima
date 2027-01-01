using static WorldDomination.Ultima.Two.PresentationTests.Video.TileSetTests.TileSetFixture;

namespace WorldDomination.Ultima.Two.PresentationTests.Video.TileSetTests;

public sealed class BitmapTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(64)]
    public void Bitmap_GivenAnOutOfRangeIndex_ShouldThrow(int index)
    {
        // Arrange.
        var tiles = TileSet.TryRead(SyntheticExe(), out _)!;

        // Act.
        var act = () => { _ = tiles.Bitmap(index); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
