namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class LoadPictureTests
{
    [Fact]
    public void LoadPicture_GivenAPictureWithATail_ShouldReadOnlyTheFirstBank()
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
    public void LoadPicture_GivenAShortFile_ShouldChangeNothing()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        bool loaded = video.LoadPicture(new byte[CgaVideo.MemorySize - 1]);

        // Assert.
        loaded.ShouldBeFalse();
    }
}
