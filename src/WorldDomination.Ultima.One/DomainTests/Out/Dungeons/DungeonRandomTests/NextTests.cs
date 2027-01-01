namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRandomTests;

public sealed class NextTests
{
    [Fact]
    public void Next_GivenASubtractiveRangeAndAWrappedSeed_ShouldMatchExactDraws()
    {
        // Arrange.
        var rng = new DungeonRandom(0);
        var wrap = new DungeonRandom(0x6db8);

        // Act.
        int[] draws = [rng.Next(1, 4), rng.Next(1, 4), rng.Next(1, 255), rng.Next(10, 99), rng.Next(1, 16)];
        int[] wrapped = [wrap.Next(1, 16), wrap.Next(1, 400)];

        // Assert.
        draws.ShouldBe(new[] { 4, 3, 220, 99, 7 });
        wrapped.ShouldBe(new[] { 1, 78 });
        DungeonRandom.ContentsSeed(DateTimeOffset.UnixEpoch).ShouldBe((ushort)0x8dc);
    }

    [Fact]
    public void Next_GivenARangeOfOneToSixteenFromEverySeed_ShouldStayWithinRange()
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
