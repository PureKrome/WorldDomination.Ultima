using static WorldDomination.Ultima.Two.PresentationTests.Idle.MapViewDrawerTests.MapViewDrawerFixture;

namespace WorldDomination.Ultima.Two.PresentationTests.Idle.MapViewDrawerTests;

public sealed class DrawTests
{
    // The left pixel of bitmap row r is colour r modulo 4 in every tile but the grass, which is all colour 1.
    [Fact]
    public void Draw_GivenARotatedField_ShouldStartAtItsTopRowAndWrapAround()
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
    public void Draw_GivenAnotherDrawAfterARotationWithoutARedraw_ShouldGiveTheSamePicture()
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
    public void Draw_GivenNothingDrawnYet_ShouldLeaveTheScreen()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        MapViewDrawer.Draw(video, Tiles(), new MapViewCells());

        // Assert.
        video.Memory.ToArray().ShouldAllBe(b => b == 0);
    }
}
