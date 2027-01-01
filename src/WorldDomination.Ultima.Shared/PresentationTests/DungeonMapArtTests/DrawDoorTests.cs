using static WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests.DungeonMapArtFixture;

namespace WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests;

public sealed class DrawDoorTests
{
    [Fact]
    public void DrawDoor_GivenTheDesignSize_ShouldBeBrownWithAnOpenCentre()
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawDoor(canvas.Fill, 0, 0, 16);

        canvas.Count(DungeonMapArt.FloorColor).ShouldBe(6 * 6);
        canvas.Count(DungeonMapArt.DoorColor).ShouldBe((14 * 14) - (6 * 6));
    }
}
