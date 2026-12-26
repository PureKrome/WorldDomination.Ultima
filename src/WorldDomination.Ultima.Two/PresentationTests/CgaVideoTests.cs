using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class CgaVideoTests
{
    [Fact]
    public void LoadPicture_PicturePlusTail_ReadsOnlyTheFirstBank()
    {
        // Arrange.
        var file = new byte[0x4080];
        file[0] = 0b1110_0100; // Pixels 3, 2, 1, 0 of row 0.
        file[CgaVideo.OddBank] = 0b0001_1011; // Pixels 0, 1, 2, 3 of row 1.
        file[^1] = 0xff;
        var video = new CgaVideo();

        // Act.
        bool loaded = video.LoadPicture(file);

        // Assert.
        loaded.ShouldBeTrue();
        video.PixelAt(0, 0).ShouldBe(3);
        video.PixelAt(1, 0).ShouldBe(2);
        video.PixelAt(2, 0).ShouldBe(1);
        video.PixelAt(3, 0).ShouldBe(0);
        video.PixelAt(0, 1).ShouldBe(0);
        video.PixelAt(3, 1).ShouldBe(3);
    }

    [Fact]
    public void LoadPicture_ShortFile_ChangesNothing()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        bool loaded = video.LoadPicture(new byte[CgaVideo.MemorySize - 1]);

        // Assert.
        loaded.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0x2000)]
    [InlineData(2, 80)]
    [InlineData(3, 0x2000 + 80)]
    [InlineData(199, 0x2000 + (99 * 80))]
    public void DrawTile_RowsOfTheTile_GoToTheBankAndRowTheOriginalUses(int row, int offset)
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
    public void DrawTile_RowsAreCopiedInOrder()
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
    public void DrawTile_OffScreenOrUnaligned_IsRefused(int x, int y)
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        var act = () => video.DrawTile(x, y, new byte[TileSet.PixelBytes]);

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void CopyFrom_AnotherScreen_TakesItsMemoryAndLaterDrawsDoNotFollow()
    {
        // Arrange.
        var source = new CgaVideo();
        source.DrawTile(0, 0, Enumerable.Repeat((byte)0xff, TileSet.PixelBytes).ToArray());
        var copy = new CgaVideo();

        // Act.
        copy.CopyFrom(source);
        source.Clear();

        // Assert.
        copy.PixelAt(0, 0).ShouldBe(3);
        source.PixelAt(0, 0).ShouldBe(0);
    }

    [Fact]
    public void Clear_AfterADraw_BlanksTheScreen()
    {
        // Arrange.
        var video = new CgaVideo();
        video.DrawTile(0, 0, Enumerable.Repeat((byte)0xff, TileSet.PixelBytes).ToArray());

        // Act.
        video.Clear();

        // Assert.
        video.Memory.ToArray().ShouldAllBe(value => value == 0);
    }

    [Fact]
    public void PixelAt_OutsideTheScreen_Throws()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => video.PixelAt(CgaVideo.Width, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => video.PixelAt(0, CgaVideo.Height));
    }

    [Fact]
    public void InvertPlayfield_Twice_RestoresThePictureAndNeverTouchesTheTextRows()
    {
        // Arrange: colour 1 at (0, 0), colour 2 at (1, 1), and ink in row 160 (below the playfield).
        var video = new CgaVideo();
        var picture = new byte[CgaVideo.MemorySize];
        picture[0] = 0b0100_0000;
        picture[CgaVideo.OddBank] = 0b0010_0000;
        picture[80 * 80] = 0b1100_0000; // Row 160.
        video.LoadPicture(picture);

        // Act.
        video.InvertPlayfield();

        // Assert: colour c is 3 - c, and row 160 is as it was.
        video.PixelAt(0, 0).ShouldBe(2);
        video.PixelAt(1, 1).ShouldBe(1);
        video.PixelAt(2, 0).ShouldBe(3);
        video.PixelAt(79, 159).ShouldBe(3);
        video.PixelAt(0, 160).ShouldBe(3);
        video.PixelAt(1, 160).ShouldBe(0);
        video.InvertPlayfield();
        video.Memory.ToArray().ShouldBe(picture);
    }

    [Fact]
    public void XorTile_TheDisc_InvertsItsPixelsAndTwiceRestoresThem()
    {
        // Arrange: a flat colour-1 picture.
        var video = new CgaVideo();
        var picture = new byte[CgaVideo.MemorySize];
        Array.Fill(picture, (byte)0x55);
        video.LoadPicture(picture);

        // Act.
        video.XorTile(0x90, 0x50, ScreenFlash.DiscRows);

        // Assert: the disc's middle (colour 3 XOR colour 1 = 2), its cut corner (unchanged), outside it.
        video.PixelAt(0x98, 0x58).ShouldBe(2);
        video.PixelAt(0x90, 0x50).ShouldBe(1);
        video.PixelAt(0x8f, 0x58).ShouldBe(1);
        video.PixelAt(0xa0, 0x58).ShouldBe(1);
        video.XorTile(0x90, 0x50, ScreenFlash.DiscRows);
        video.Memory.ToArray().ShouldBe(picture);
    }

    [Fact]
    public void XorTile_OffTheScreen_IsRefused()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => video.XorTile(CgaVideo.Width - 4, 0, ScreenFlash.DiscRows));
    }
}
