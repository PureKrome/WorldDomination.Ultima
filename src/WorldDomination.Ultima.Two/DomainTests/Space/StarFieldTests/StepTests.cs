namespace WorldDomination.Ultima.Two.DomainTests.Space.StarFieldTests;

public sealed class StepTests
{
    [Fact]
    public void Step_GivenAStarRightOfAndBelowTheVanishingPoint_ShouldMoveAwayByTheDistanceTable()
    {
        // Arrange: x distance 0x20 -> table entry 2 (+3); y distance 0x10 -> entry 1 (+2).
        var stars = new StarField();
        stars.Initialize();
        stars.SetStar(0, 0xa0, 0x50);

        // Act.
        stars.Step();

        // Assert.
        stars.X(0).ShouldBe((byte)0xa3);
        stars.Y(0).ShouldBe((byte)0x52);
    }

    [Fact]
    public void Step_GivenAStarLeftOfAndAboveTheVanishingPoint_ShouldMoveTheOtherWay()
    {
        // Arrange: x is 0x10 left of 0x80 (distance index 0, -1); y is 0x30 above 0x40 (index 2, -3).
        var stars = new StarField();
        stars.Initialize();
        stars.SetStar(0, 0x70, 0x10);

        // Act.
        stars.Step();

        // Assert: 0x70 - 1, and (0x40 - 0x10 - 1) >> 4 = 2 so 0x10 - 3.
        stars.X(0).ShouldBe((byte)0x6f);
        stars.Y(0).ShouldBe((byte)0x0d);
    }

    [Theory]
    [InlineData(0xff, 0x50)]
    [InlineData(0x00, 0x50)]
    [InlineData(0xa0, 0x7f)]
    [InlineData(0xa0, 0x00)]
    public void Step_GivenAStarThatWouldLeaveTheScreen_ShouldPlaceItAgainFromTheGenerator(int x, int y)
    {
        // Arrange: the star leaves at x past 0xff or below 0, y past 0x7f or below 0.
        var stars = new StarField();
        stars.Initialize();
        var expected = new StarField();
        expected.Initialize();
        stars.SetStar(0, (byte)x, (byte)y);

        // Act.
        stars.Step();

        // Assert: star 0 is first, so it takes the two draws that follow the 128 of Initialize.
        stars.X(0).ShouldBe(expected.NextGeneratorByte());
        stars.Y(0).ShouldBe((byte)(expected.NextGeneratorByte() & 0x7f));
    }
}
