using static WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests.DungeonMapArtFixture;

namespace WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests;

public sealed class DrawWallTests
{
    [Fact]
    public void DrawWall_GivenTheDesignSize_ShouldFillAFourteenSquare()
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawWall(canvas.Fill, 0, 0, 16);

        canvas.Count(DungeonMapArt.WallColor).ShouldBe(14 * 14);
    }
}
