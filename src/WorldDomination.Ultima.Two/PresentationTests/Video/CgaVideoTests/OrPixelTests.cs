namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class OrPixelTests
{
    [Fact]
    public void OrPixel_GivenTwoPixelsInOneByte_ShouldKeepBoth()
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
    public void OrPixel_GivenColourOneUnderneath_ShouldReachColourThree()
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
    public void OrPixel_GivenAPositionOffTheScreen_ShouldRefuseTheDraw()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        var exception = Record.Exception(() => video.OrPixel(0, 200));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
