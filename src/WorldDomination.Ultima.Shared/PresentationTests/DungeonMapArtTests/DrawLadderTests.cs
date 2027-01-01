using static WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests.DungeonMapArtFixture;

namespace WorldDomination.Ultima.Shared.PresentationTests.DungeonMapArtTests;

public sealed class DrawLadderTests
{
    [Theory]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 14)]
    public void DrawLadder_GivenTheDesignSizeAndAnEndToGoTo_ShouldHaveATriangleAtThatEnd(bool up, bool down, int triangleRow)
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawLadder(canvas.Fill, 0, 0, 16, up, down);

        // The triangle's tip row is 2 wide at its end of the cell; the other end has only the rails.
        canvas.Pixels[(triangleRow * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
        canvas.Pixels[(triangleRow * 16) + 8].ShouldBe(DungeonMapArt.LadderColor);
        canvas.Pixels[(8 * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
    }

    [Fact]
    public void DrawLadder_GivenBothWays_ShouldHaveBothTriangles()
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawLadder(canvas.Fill, 0, 0, 16, up: true, down: true);

        canvas.Pixels[(1 * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
        canvas.Pixels[(14 * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(12)]
    public void DrawLadder_GivenSmallerCells_ShouldStayInsideTheirCellAndKeepEveryStroke(int cell)
    {
        var canvas = new Canvas(cell * 3);

        // Draw into the middle cell of a 3 x 3 block, so a stroke that spills over would show on the border cells.
        DungeonMapArt.DrawLadder(canvas.Fill, cell, cell, cell, up: true, down: true);
        DungeonMapArt.DrawPlayer(canvas.Fill, cell, cell, cell, MapFacing.East);

        canvas.Count(DungeonMapArt.LadderColor).ShouldBeGreaterThan(0);
        canvas.Count(DungeonMapArt.PlayerColor).ShouldBeGreaterThan(0);
        Enumerable.Range(0, cell * 3).All(i => canvas.Pixels[i] == 0 && canvas.Pixels[(((cell * 3) - 1) * cell * 3) + i] == 0).ShouldBeTrue();
        Enumerable.Range(0, cell * 3).All(i => canvas.Pixels[i * cell * 3] == 0 && canvas.Pixels[(i * cell * 3) + (cell * 3) - 1] == 0).ShouldBeTrue();
    }
}
