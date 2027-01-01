using Bcd = WorldDomination.Ultima.Two.Domain.Overworld.Bcd;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld.BcdTests;

public sealed class SubtractTests
{
    [Fact]
    public void Subtract_GivenABorrowThatCrossesBytes_ShouldTakeFoodFromFourToThreeNinetyNine()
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
    public void Subtract_GivenABorrowThatLeavesTheFirstByte_ShouldReportDeath()
    {
        // Arrange.
        byte[] food = [0x00, 0x00, 0x10];

        // Act.
        bool survived = Bcd.Subtract(food, 0x19);

        // Assert.
        survived.ShouldBeFalse();
    }
}
