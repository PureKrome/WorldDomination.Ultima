namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class ClearTests
{
    [Fact]
    public void Clear_GivenAPriorDraw_ShouldBlankTheScreen()
    {
        // Arrange.
        var video = new CgaVideo();
        video.DrawTile(0, 0, Enumerable.Repeat((byte)0xff, TileSet.PixelBytes).ToArray());

        // Act.
        video.Clear();

        // Assert.
        video.Memory.ToArray().ShouldAllBe(value => value == 0);
    }
}
