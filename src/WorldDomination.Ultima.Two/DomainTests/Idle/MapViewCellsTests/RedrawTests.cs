using static WorldDomination.Ultima.Two.DomainTests.Idle.MapViewCellsTests.MapViewCellsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Idle.MapViewCellsTests;

public sealed class RedrawTests
{
    [Fact]
    public void Redraw_GivenTheFirstRedraw_ShouldDrawEveryCell()
    {
        // Arrange.
        var cells = new MapViewCells();

        // Act.
        int drawn = cells.Redraw(View(), new TileAnimation());

        // Assert.
        drawn.ShouldBe(MapViewCells.Count);
        cells.Value(0).ShouldBe(Grass);
    }

    [Fact]
    public void Redraw_GivenNothingChanged_ShouldDrawOnlyThePlayerWaterAndField()
    {
        // Arrange.
        var cells = new MapViewCells();
        var animation = new TileAnimation();
        byte[] view = View((3, TileAnimation.WaterView), (7, TileAnimation.FieldView));
        cells.Redraw(view, animation);
        animation.Rotate();

        // Act.
        int drawn = cells.Redraw(view, animation);

        // Assert.
        drawn.ShouldBe(3);
        cells.TopRow(3).ShouldBe(4);
        cells.TopRow(7).ShouldBe(1);
        cells.TopRow(PlayerCell).ShouldBe(0);
    }

    // In the plane water that stays keeps its old rotation, while a cell that becomes water takes the present one.
    [Fact]
    public void Redraw_GivenWaterFrozen_ShouldKeepOldWaterAndDrawNewWaterAndTheField()
    {
        // Arrange.
        var cells = new MapViewCells();
        var animation = new TileAnimation();
        cells.Redraw(View((3, TileAnimation.WaterView), (7, TileAnimation.FieldView)), animation);
        animation.Rotate();

        // Act.
        int drawn = cells.Redraw(View((3, TileAnimation.WaterView), (4, TileAnimation.WaterView), (7, TileAnimation.FieldView)), animation, freezeWater: true);

        // Assert.
        drawn.ShouldBe(3);
        cells.TopRow(3).ShouldBe(0);
        cells.TopRow(4).ShouldBe(4);
        cells.TopRow(7).ShouldBe(1);
    }

    [Fact]
    public void Redraw_GivenTheWrongLength_ShouldBeRefused()
    {
        // Arrange.
        var cells = new MapViewCells();

        // Act.
        var act = () => { cells.Redraw(new byte[MapViewCells.Count - 1], new TileAnimation()); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }
}
