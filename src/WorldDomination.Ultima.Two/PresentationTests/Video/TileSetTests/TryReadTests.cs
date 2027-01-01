using static WorldDomination.Ultima.Two.PresentationTests.Video.TileSetTests.TileSetFixture;

namespace WorldDomination.Ultima.Two.PresentationTests.Video.TileSetTests;

public sealed class TryReadTests
{
    [Fact]
    public void TryRead_GivenAnImageLaidOutLikeTheOriginal_ShouldReturnTheBitmaps()
    {
        // Arrange.
        var exe = SyntheticExe();

        // Act.
        var tiles = TileSet.TryRead(exe, out string? problem);

        // Assert.
        problem.ShouldBeNull();
        tiles.ShouldNotBeNull();
        tiles.Bitmap(0)[0].ShouldBe((byte)0);
        tiles.Bitmap(5)[0].ShouldBe((byte)5);
        tiles.Bitmap(63)[TileSet.PixelBytes - 1].ShouldBe((byte)63);
    }

    [Fact]
    public void TryRead_GivenNotAnExecutable_ShouldRefuseIt()
    {
        // Arrange.
        var exe = SyntheticExe();
        exe[0] = 0;

        // Act.
        var tiles = TileSet.TryRead(exe, out string? problem);

        // Assert.
        tiles.ShouldBeNull();
        problem.ShouldNotBeNull();
    }

    [Fact]
    public void TryRead_GivenAnImageThatIsTooShort_ShouldRefuseIt()
    {
        // Arrange.
        var exe = SyntheticExe()[..(DataStart + 0x630)];

        // Act.
        var tiles = TileSet.TryRead(exe, out string? problem);

        // Assert.
        tiles.ShouldBeNull();
        problem.ShouldNotBeNull();
    }

    [Fact]
    public void TryRead_GivenAWrongPointerTable_ShouldRefuseIt()
    {
        // Arrange.
        var exe = SyntheticExe();
        exe[DataStart + 0x5b0 + 6]++;

        // Act.
        var tiles = TileSet.TryRead(exe, out string? problem);

        // Assert.
        tiles.ShouldBeNull();
        problem.ShouldNotBeNull();
    }

    [Fact]
    public void TryRead_GivenAWrongBitmapHeader_ShouldRefuseIt()
    {
        // Arrange.
        var exe = SyntheticExe();
        exe[DataStart + 0x630 + (3 * 0x42) + 1] = 8;

        // Act.
        var tiles = TileSet.TryRead(exe, out string? problem);

        // Assert.
        tiles.ShouldBeNull();
        problem.ShouldNotBeNull();
    }
}
