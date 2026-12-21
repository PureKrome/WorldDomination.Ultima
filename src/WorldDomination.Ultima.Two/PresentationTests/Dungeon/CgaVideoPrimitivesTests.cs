using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests.Dungeon;

public sealed class CgaVideoPrimitivesTests
{
    [Fact]
    public void OrPixel_TwoPixelsInOneByte_KeepsBoth()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        video.OrPixel(5, 3);
        video.OrPixel(6, 3);

        // Assert.
        video.PixelAt(5, 3).ShouldBe(3);
        video.PixelAt(6, 3).ShouldBe(3);
        video.PixelAt(4, 3).ShouldBe(0);
        video.PixelAt(7, 3).ShouldBe(0);
    }

    [Fact]
    public void OrPixel_OverColourOne_ReachesColourThree()
    {
        // Arrange.
        var video = new CgaVideo();
        video.FillBlock(0, 0, 0x55);

        // Act.
        video.OrPixel(0, 0);

        // Assert.
        video.PixelAt(0, 0).ShouldBe(3);
        video.PixelAt(1, 0).ShouldBe(1);
    }

    [Fact]
    public void OrPixel_OffTheScreen_IsRefused()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        var exception = Record.Exception(() => video.OrPixel(0, 200));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void FillBlock_Block_FillsFourRowsOfOneByte()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        video.FillBlock(10, 20, 0xcc);

        // Assert.
        for (int row = 20; row < 24; row++)
        {
            video.PixelAt(40, row).ShouldBe(3);
            video.PixelAt(41, row).ShouldBe(0);
            video.PixelAt(42, row).ShouldBe(3);
            video.PixelAt(44, row).ShouldBe(0);
        }

        video.PixelAt(40, 19).ShouldBe(0);
        video.PixelAt(40, 24).ShouldBe(0);
    }

    [Theory]
    [InlineData(79)]
    public void FillBlock_LastColumnOfTheRow_IsDrawn(int column)
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        video.FillBlock(column, 10, 0xff);

        // Assert.
        video.PixelAt(316, 10).ShouldBe(3);
        video.PixelAt(319, 13).ShouldBe(3);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(81)]
    [InlineData(400)]
    public void FillBlock_ColumnOutsideTheRow_IsRefusedAndWritesNothing(int column)
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        var exception = Record.Exception(() => video.FillBlock(column, 10, 0xff));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
        video.Memory.ToArray().ShouldAllBe(b => b == 0);
    }

    [Fact]
    public void ClearPlayfield_Clears0x1900BytesOfEachBank()
    {
        // Arrange.
        var video = new CgaVideo();
        video.OrPixel(0, 158);
        video.OrPixel(0, 159);
        video.OrPixel(0, 160);
        video.OrPixel(0, 161);

        // Act.
        video.ClearPlayfield();

        // Assert.
        video.PixelAt(0, 158).ShouldBe(0);
        video.PixelAt(0, 159).ShouldBe(0);
        video.PixelAt(0, 160).ShouldBe(3);
        video.PixelAt(0, 161).ShouldBe(3);
    }
}
