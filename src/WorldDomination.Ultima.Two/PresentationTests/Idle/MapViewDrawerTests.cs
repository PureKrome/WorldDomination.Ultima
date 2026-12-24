using WorldDomination.Ultima.Two.Domain.Idle;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Idle;

namespace WorldDomination.Ultima.Two.PresentationTests.Idle;

public sealed class MapViewDrawerTests
{
    private const byte Grass = 4;
    private const int WaterCell = 21;

    // The left pixel of bitmap row r is colour r modulo 4 in every tile but the grass, which is all colour 1.
    [Fact]
    public void Draw_RotatedField_StartsAtItsTopRowAndWrapsAround()
    {
        // Arrange.
        var animation = new TileAnimation();
        animation.Rotate();
        var cells = Cells(animation, TileAnimation.FieldView);
        var video = new CgaVideo();

        // Act.
        MapViewDrawer.Draw(video, Tiles(), cells);

        // Assert: cell 21 is column 1, row 1.
        video.PixelAt(16, 16).ShouldBe(1);
        video.PixelAt(16, 17).ShouldBe(2);
        video.PixelAt(16, 31).ShouldBe(0);
        video.PixelAt(0, 0).ShouldBe(1);
        video.PixelAt(0, 1).ShouldBe(1);
    }

    [Fact]
    public void Draw_AgainAfterARotationWithoutARedraw_GivesTheSamePicture()
    {
        // Arrange.
        var animation = new TileAnimation();
        var cells = Cells(animation, TileAnimation.FieldView);
        var video = new CgaVideo();
        MapViewDrawer.Draw(video, Tiles(), cells);
        byte[] before = video.Memory.ToArray();
        animation.Rotate();

        // Act.
        MapViewDrawer.Draw(video, Tiles(), cells);

        // Assert.
        video.Memory.ToArray().ShouldBe(before);
    }

    [Fact]
    public void Draw_NothingDrawnYet_LeavesTheScreen()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        MapViewDrawer.Draw(video, Tiles(), new MapViewCells());

        // Assert.
        video.Memory.ToArray().ShouldAllBe(b => b == 0);
    }

    private static MapViewCells Cells(TileAnimation animation, byte value)
    {
        var view = new byte[MapViewCells.Count];
        Array.Fill(view, Grass);
        view[WaterCell] = value;
        var cells = new MapViewCells();
        cells.Redraw(view, animation);
        return cells;
    }

    private static TileSet Tiles()
    {
        var pixels = new byte[TileSet.Count * TileSet.PixelBytes];
        for (int i = 0; i < pixels.Length; i++)
        {
            int row = i % TileSet.PixelBytes / TileSet.RowBytes;
            pixels[i] = i / TileSet.PixelBytes == Grass >> 1 ? (byte)0x55 : (byte)((row & 3) << 6);
        }

        return TileSet.FromPixels(pixels);
    }
}
