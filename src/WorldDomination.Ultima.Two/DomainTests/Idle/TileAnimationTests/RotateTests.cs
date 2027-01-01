using static WorldDomination.Ultima.Two.DomainTests.Idle.MapViewCellsTests.MapViewCellsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Idle.TileAnimationTests;

public sealed class RotateTests
{
    [Fact]
    public void Rotate_GivenFourRotations_ShouldBringWaterBackAndMoveTheFieldFourRows()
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
    public void Rotate_GivenSixteenRotations_ShouldBringTheFieldBack()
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
    public void Rotate_GivenNoRedraw_ShouldNotChangeThePicture()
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
}
