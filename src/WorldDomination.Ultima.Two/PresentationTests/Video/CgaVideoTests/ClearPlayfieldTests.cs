namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class ClearPlayfieldTests
{
    [Fact]
    public void ClearPlayfield_GivenAnyScreen_ShouldClear0x1900BytesOfEachBank()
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
