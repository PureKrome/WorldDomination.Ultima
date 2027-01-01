using static WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests.DungeonMapArtFixture;

namespace WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests;

public sealed class DrawPlayerTests
{
    [Theory]
    [InlineData(MapFacing.North, 5, 3)]
    [InlineData(MapFacing.South, 5, 13)]
    [InlineData(MapFacing.West, 3, 5)]
    [InlineData(MapFacing.East, 13, 5)]
    public void DrawPlayer_GivenEachFacing_ShouldPointTheWayItFaces(MapFacing facing, int tipX, int tipY)
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawPlayer(canvas.Fill, 0, 0, 16, facing);

        // The tip is a single pair of pixels on the facing edge; the arrow's far end is wider.
        (facing is MapFacing.North or MapFacing.South ? canvas.Pixels[(tipY * 16) + 7] : canvas.Pixels[(7 * 16) + tipX]).ShouldBe(DungeonMapArt.PlayerColor);
        canvas.Count(DungeonMapArt.PlayerColor).ShouldBeGreaterThan(30);
    }
}
