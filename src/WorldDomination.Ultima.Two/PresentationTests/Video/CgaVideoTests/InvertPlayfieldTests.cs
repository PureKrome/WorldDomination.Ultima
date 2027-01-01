namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class InvertPlayfieldTests
{
    [Fact]
    public void InvertPlayfield_GivenItIsCalledTwice_ShouldRestoreThePictureAndNeverTouchTheTextRows()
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
}
