using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

public sealed class StarFieldTests
{
    [Fact]
    public void NextGeneratorByte_FromTheSeed_FollowsTheSixDigitRecurrence()
    {
        // Arrange: 6d5b seeds the pair 0x3b, 0x67; each draw is first + 9 + second + carry of the first add, and the old first becomes the second.
        var stars = new StarField();

        // Act.
        byte[] draws = [stars.NextGeneratorByte(), stars.NextGeneratorByte(), stars.NextGeneratorByte(), stars.NextGeneratorByte()];

        // Assert: 3b+9+67 = ab; ab+9+3b = ef; ef+9+ab = 1a3 -> a3; a3+9+ef = 19b -> 9b.
        draws.ShouldBe([0xab, 0xef, 0xa3, 0x9b]);
    }

    [Fact]
    public void Initialize_PlacesStarsFromHighToLowTakingXThenY()
    {
        // Arrange.
        var stars = new StarField();

        // Act.
        stars.Initialize();

        // Assert: star 63 takes the first two draws, y masked to 0x7f.
        stars.X(63).ShouldBe((byte)0xab);
        stars.Y(63).ShouldBe((byte)(0xef & 0x7f));
        stars.X(62).ShouldBe((byte)0xa3);
        stars.Y(62).ShouldBe((byte)(0x9b & 0x7f));
    }

    [Fact]
    public void Step_StarRightOfAndBelowTheVanishingPoint_MovesAwayByTheDistanceTable()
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
    public void Step_StarLeftOfAndAboveTheVanishingPoint_MovesTheOtherWay()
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
    public void Step_StarThatWouldLeaveTheScreen_IsPlacedAgainFromTheGenerator(int x, int y)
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
