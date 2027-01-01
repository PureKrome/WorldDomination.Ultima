namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class PixelAtTests
{
    [Fact]
    public void PixelAt_GivenAPointOutsideTheScreen_ShouldThrow()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => video.PixelAt(CgaVideo.Width, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => video.PixelAt(0, CgaVideo.Height));
    }
}
