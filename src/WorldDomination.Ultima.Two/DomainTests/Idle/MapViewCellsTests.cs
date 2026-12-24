using WorldDomination.Ultima.Two.Domain.Idle;

namespace WorldDomination.Ultima.Two.DomainTests.Idle;

public sealed class MapViewCellsTests
{
    private const byte Grass = 4;
    private const int PlayerCell = 109;

    [Fact]
    public void Rotate_FourTimes_BringsWaterBackAndMovesTheFieldFourRows()
    {
        // Arrange.
        var animation = new TileAnimation();
        var water = new List<int>();

        // Act.
        for (int i = 0; i < 4; i++)
        {
            animation.Rotate();
            water.Add(animation.WaterRow);
        }

        // Assert.
        water.ShouldBe([4, 8, 12, 0]);
        animation.FieldRow.ShouldBe(4);
    }

    [Fact]
    public void Rotate_SixteenTimes_BringsTheFieldBack()
    {
        // Arrange.
        var animation = new TileAnimation();

        // Act.
        for (int i = 0; i < TileAnimation.Rows; i++)
        {
            animation.Rotate();
        }

        // Assert.
        animation.FieldRow.ShouldBe(0);
    }

    [Fact]
    public void Redraw_FirstTime_DrawsEveryCell()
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
    public void Redraw_NothingChanged_DrawsOnlyThePlayerWaterAndField()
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

    [Fact]
    public void Rotate_WithoutARedraw_DoesNotChangeThePicture()
    {
        // Arrange.
        var cells = new MapViewCells();
        var animation = new TileAnimation();
        cells.Redraw(View((3, TileAnimation.WaterView)), animation);

        // Act.
        animation.Rotate();

        // Assert.
        cells.TopRow(3).ShouldBe(0);
    }

    // In the plane water that stays keeps its old rotation, while a cell that becomes water takes the present one.
    [Fact]
    public void Redraw_WaterFrozen_KeepsOldWaterAndDrawsNewWaterAndTheField()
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
    public void Reset_AfterADraw_MakesTheNextRedrawDrawEverything()
    {
        // Arrange.
        var cells = new MapViewCells();
        var animation = new TileAnimation();
        cells.Redraw(View(), animation);

        // Act.
        cells.Reset();

        // Assert.
        cells.Value(0).ShouldBe(MapViewCells.NotDrawn);
        cells.Redraw(View(), animation).ShouldBe(MapViewCells.Count);
    }

    [Fact]
    public void Redraw_WrongLength_IsRefused()
    {
        // Arrange.
        var cells = new MapViewCells();

        // Act.
        var act = () => { cells.Redraw(new byte[MapViewCells.Count - 1], new TileAnimation()); };

        // Assert.
        Should.Throw<ArgumentOutOfRangeException>(act);
    }

    private static byte[] View(params (int Index, byte Value)[] changes)
    {
        var view = new byte[MapViewCells.Count];
        Array.Fill(view, Grass);
        view[PlayerCell] = 0x78;
        foreach (var (index, value) in changes)
        {
            view[index] = value;
        }

        return view;
    }
}
