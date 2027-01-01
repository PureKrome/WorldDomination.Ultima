namespace WorldDomination.Ultima.Two.DomainTests.Combat.ScreenFlashTests;

public sealed class DiscTowardTests
{
    [Theory]
    [InlineData(Direction.North, 0x90, 0x40)]
    [InlineData(Direction.South, 0x90, 0x60)]
    [InlineData(Direction.East, 0xa0, 0x50)]
    [InlineData(Direction.West, 0x80, 0x50)]
    public void DiscToward_GivenEachDirection_ShouldBeOneCellFromThePlayer(Direction direction, int x, int y)
    {
        // Act.
        var flash = ScreenFlash.DiscToward(direction);

        // Assert: 523e picks one of the four constants 525e, 5267, 5270, 5279.
        flash.ShouldBe(new ScreenFlash(FlashShape.Disc, x, y));
    }
}
