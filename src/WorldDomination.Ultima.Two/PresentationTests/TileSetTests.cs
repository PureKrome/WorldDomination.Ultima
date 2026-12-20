using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class TileSetTests
{
    private const int HeaderBytes = 0x200;
    private const int DataStart = HeaderBytes + 0x7410;

    [Fact]
    public void TryRead_AnImageLaidOutLikeTheOriginal_ReturnsTheBitmaps()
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
    public void TryRead_NotAnExecutable_IsRefused()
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
    public void TryRead_TooShort_IsRefused()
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
    public void TryRead_WrongPointerTable_IsRefused()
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
    public void TryRead_WrongBitmapHeader_IsRefused()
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

    [Theory]
    [InlineData(-1)]
    [InlineData(64)]
    public void Bitmap_OutOfRange_Throws(int index)
    {
        // Arrange.
        var tiles = TileSet.TryRead(SyntheticExe(), out _)!;

        // Act.
        var act = () => { _ = tiles.Bitmap(index); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }

    // An MZ image with a 0x200 byte header (0x20 paragraphs), 0x7410 bytes of code and the data segment's tile table and bitmaps; bitmap n is filled with n.
    internal static byte[] SyntheticExe()
    {
        var exe = new byte[DataStart + 0x16b0];
        exe[0] = (byte)'M';
        exe[1] = (byte)'Z';
        exe[8] = 0x20;
        for (int n = 0; n < TileSet.Count; n++)
        {
            int pointer = 0x630 + (0x42 * n);
            exe[DataStart + 0x5b0 + (2 * n)] = (byte)pointer;
            exe[DataStart + 0x5b0 + (2 * n) + 1] = (byte)(pointer >> 8);
            exe[DataStart + pointer] = 4;
            exe[DataStart + pointer + 1] = 0x10;
            Array.Fill(exe, (byte)n, DataStart + pointer + 2, TileSet.PixelBytes);
        }

        return exe;
    }
}
