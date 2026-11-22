using WorldDomination.Ultima.One.Domain.Out.Dungeons;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class DungeonRandomRangeTests
{
    [Fact]
    public void Next_OneToSixteenFromEverySeed_StaysWithinRange()
    {
        // Arrange.
        int min = int.MaxValue;
        int max = int.MinValue;

        // Act.
        for (int seed = 0; seed <= ushort.MaxValue; seed++)
        {
            int draw = new DungeonRandom((ushort)seed).Next(1, 16);
            min = Math.Min(min, draw);
            max = Math.Max(max, draw);
        }

        // Assert.
        min.ShouldBe(1);
        max.ShouldBe(16);
    }
}
