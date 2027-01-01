namespace WorldDomination.Ultima.Two.PresentationTests.Video.HelmMapTests;

public sealed class DrawExploredTests
{
    [Fact]
    public void DrawExplored_GivenSomeExploredCells_ShouldDrawOnlyTheExploredCells()
    {
        // Arrange.
        var video = new CgaVideo();
        var map = WorldMap.Empty;
        for (int i = 0; i < 64; i++)
        {
            map.SetTile((byte)i, (byte)i, 0x08);
        }

        // Act.
        HelmMap.DrawExplored(video, map, (x, _) => x < 32, null);

        // Assert.
        video.PixelAt(HelmMap.OverlayOriginX + (10 * 4) + 1, HelmMap.OverlayOriginY + (10 * 3)).ShouldBe(3);
        video.PixelAt(HelmMap.OverlayOriginX + (40 * 4) + 1, HelmMap.OverlayOriginY + (40 * 3)).ShouldBe(0);
    }
}
