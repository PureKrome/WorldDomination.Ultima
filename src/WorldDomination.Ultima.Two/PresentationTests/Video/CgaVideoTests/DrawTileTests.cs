namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class DrawTileTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0x2000)]
    [InlineData(2, 80)]
    [InlineData(3, 0x2000 + 80)]
    [InlineData(199, 0x2000 + (99 * 80))]
    public void DrawTile_GivenATileWithRows_ShouldPutEachRowInTheBankAndRowTheOriginalUses(int row, int offset)
    {
        // Arrange.
        var video = new CgaVideo();
        var rows = new byte[TileSet.PixelBytes];
        Array.Fill(rows, (byte)0xff);

        // Act: a tile whose top row is `row` covers rows row..row+15, so use a tile 16 rows above the end when needed.
        int top = Math.Min(row, CgaVideo.Height - TileSet.Side);
        video.DrawTile(16, top, rows);

        // Assert.
        int expected = (((row & 1) * 0x2000) + ((row >> 1) * 80)) + 4;
        expected.ShouldBe(offset + 4);
        video.Memory[expected].ShouldBe((byte)0xff);
        video.Memory[expected + 3].ShouldBe((byte)0xff);
        video.Memory[expected + 4].ShouldBe((byte)0);
    }

    [Fact]
    public void DrawTile_GivenATileWithRows_ShouldCopyTheRowsInOrder()
    {
        // Arrange.
        var rows = new byte[TileSet.PixelBytes];
        for (int row = 0; row < TileSet.Side; row++)
        {
            Array.Fill(rows, (byte)(row + 1), row * TileSet.RowBytes, TileSet.RowBytes);
        }

        var video = new CgaVideo();

        // Act.
        video.DrawTile(0, 32, rows);

        // Assert: tile row r is screen row 32 + r; row 33 is in the odd bank.
        video.Memory[(32 / 2) * 80].ShouldBe((byte)1);
        video.Memory[0x2000 + (33 / 2) * 80].ShouldBe((byte)2);
        video.Memory[(34 / 2) * 80].ShouldBe((byte)3);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(-4, 0)]
    [InlineData(308, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 185)]
    public void DrawTile_GivenAnOffScreenOrUnalignedPosition_ShouldRefuseTheDraw(int x, int y)
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        var act = () => video.DrawTile(x, y, new byte[TileSet.PixelBytes]);

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
