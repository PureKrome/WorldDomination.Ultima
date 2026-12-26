using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.Shared.PresentationTests;

public sealed class DungeonMapArtTests
{
    private sealed class Canvas(int side)
    {
        public int[] Pixels { get; } = new int[side * side];

        public void Fill(int x, int y, int width, int height, int color)
        {
            for (int row = y; row < y + height; row++)
            {
                for (int column = x; column < x + width; column++)
                {
                    Pixels[(row * side) + column] = color;
                }
            }
        }

        public int Count(int color) => Pixels.Count(p => p == color);
    }

    [Fact]
    public void Open_AtDesignSize_FillsFourteenSquareInsideTheGap()
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawOpen(canvas.Fill, 0, 0, 16);

        canvas.Count(DungeonMapArt.FloorColor).ShouldBe(14 * 14);
        canvas.Pixels[0].ShouldBe(0);
        canvas.Pixels[(1 * 16) + 1].ShouldBe(DungeonMapArt.FloorColor);
    }

    [Fact]
    public void Wall_AtDesignSize_FillsFourteenSquare()
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawWall(canvas.Fill, 0, 0, 16);

        canvas.Count(DungeonMapArt.WallColor).ShouldBe(14 * 14);
    }

    [Fact]
    public void Door_AtDesignSize_IsBrownWithAnOpenCentre()
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawDoor(canvas.Fill, 0, 0, 16);

        canvas.Count(DungeonMapArt.FloorColor).ShouldBe(6 * 6);
        canvas.Count(DungeonMapArt.DoorColor).ShouldBe((14 * 14) - (6 * 6));
    }

    [Theory]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 14)]
    public void Ladder_AtDesignSize_HasATriangleAtTheEndItGoes(bool up, bool down, int triangleRow)
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawLadder(canvas.Fill, 0, 0, 16, up, down);

        // The triangle's tip row is 2 wide at its end of the cell; the other end has only the rails.
        canvas.Pixels[(triangleRow * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
        canvas.Pixels[(triangleRow * 16) + 8].ShouldBe(DungeonMapArt.LadderColor);
        canvas.Pixels[(8 * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
    }

    [Fact]
    public void Ladder_BothWays_HasBothTriangles()
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawLadder(canvas.Fill, 0, 0, 16, up: true, down: true);

        canvas.Pixels[(1 * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
        canvas.Pixels[(14 * 16) + 7].ShouldBe(DungeonMapArt.LadderColor);
    }

    [Theory]
    [InlineData(MapFacing.North, 5, 3)]
    [InlineData(MapFacing.South, 5, 13)]
    [InlineData(MapFacing.West, 3, 5)]
    [InlineData(MapFacing.East, 13, 5)]
    public void Player_PointsTheWayItFaces(MapFacing facing, int tipX, int tipY)
    {
        var canvas = new Canvas(16);

        DungeonMapArt.DrawPlayer(canvas.Fill, 0, 0, 16, facing);

        // The tip is a single pair of pixels on the facing edge; the arrow's far end is wider.
        (facing is MapFacing.North or MapFacing.South ? canvas.Pixels[(tipY * 16) + 7] : canvas.Pixels[(7 * 16) + tipX]).ShouldBe(DungeonMapArt.PlayerColor);
        canvas.Count(DungeonMapArt.PlayerColor).ShouldBeGreaterThan(30);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(12)]
    public void SmallerCells_StayInsideTheirCell_AndKeepEveryStroke(int cell)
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
