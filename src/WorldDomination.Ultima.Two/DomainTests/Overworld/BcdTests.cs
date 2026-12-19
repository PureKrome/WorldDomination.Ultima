using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class BcdTests
{
    [Theory]
    [InlineData(0x45, 0x19, false, 0x26, false)]
    [InlineData(0x10, 0x19, false, 0x91, true)]
    [InlineData(0x00, 0x00, true, 0x99, true)]
    [InlineData(0x50, 0x05, false, 0x45, false)]
    [InlineData(0x04, 0x00, true, 0x03, false)]
    public void SubtractWithBorrow_Operands_GiveDecimalAdjustedDifference(int minuend, int subtrahend, bool borrowIn, int expected, bool expectedBorrow)
    {
        // Arrange and act.
        byte result = Bcd.SubtractWithBorrow((byte)minuend, (byte)subtrahend, borrowIn, out bool borrow);

        // Assert.
        result.ShouldBe((byte)expected);
        borrow.ShouldBe(expectedBorrow);
    }

    [Fact]
    public void SubtractWithBorrow_InvalidBcdByte_FollowsTheDasRules()
    {
        // Arrange and act: 0xa0 is above 0x99, so the high adjust applies and the borrow is set.
        byte result = Bcd.SubtractWithBorrow(0xa0, 0x00, false, out bool borrow);

        // Assert.
        result.ShouldBe((byte)0x40);
        borrow.ShouldBeTrue();
    }

    [Fact]
    public void Subtract_BorrowCrossesBytes_FoodGoesFromFourToThreeNinetyNine()
    {
        // Arrange.
        byte[] food = [0x04, 0x00, 0x00];

        // Act.
        bool survived = Bcd.Subtract(food, 0x19);

        // Assert.
        survived.ShouldBeTrue();
        food.ShouldBe([0x03, 0x99, 0x81]);
    }

    [Fact]
    public void Subtract_BorrowLeavesTheFirstByte_ReportsDeath()
    {
        // Arrange.
        byte[] food = [0x00, 0x00, 0x10];

        // Act.
        bool survived = Bcd.Subtract(food, 0x19);

        // Assert.
        survived.ShouldBeFalse();
    }
}
