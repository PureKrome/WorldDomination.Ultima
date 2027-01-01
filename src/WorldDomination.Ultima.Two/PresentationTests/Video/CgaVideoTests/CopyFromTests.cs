namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class CopyFromTests
{
    [Fact]
    public void CopyFrom_GivenAnotherScreen_ShouldTakeItsMemoryAndNotFollowLaterDraws()
    {
        // Arrange.
        var source = new CgaVideo();
        source.DrawTile(0, 0, Enumerable.Repeat((byte)0xff, TileSet.PixelBytes).ToArray());
        var copy = new CgaVideo();

        // Act.
        copy.CopyFrom(source);
        source.Clear();

        // Assert.
        copy.PixelAt(0, 0).ShouldBe(3);
        source.PixelAt(0, 0).ShouldBe(0);
    }
}
