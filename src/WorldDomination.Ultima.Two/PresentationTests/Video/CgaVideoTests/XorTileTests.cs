namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class XorTileTests
{
    [Fact]
    public void XorTile_GivenTheDisc_ShouldInvertItsPixelsAndRestoreThemOnTheSecondCall()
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
    public void XorTile_GivenAPositionOffTheScreen_ShouldRefuseTheDraw()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => video.XorTile(CgaVideo.Width - 4, 0, ScreenFlash.DiscRows));
    }
}
