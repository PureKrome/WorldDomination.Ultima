using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainRandomTests;

public sealed class NextTests
{
    [Fact]
    public void Next_GivenARecordAndDosClockSeed_ShouldFoldInclusiveRanges()
    {
        // Arrange.
        byte[] player = Player(100, 100);
        Word(player, 0x32, 0x1234);
        var localTime = new DateTimeOffset(2000, 1, 1, 12, 34, 56, 780, TimeSpan.Zero);

        // Act.
        ushort seed = MondainRandom.Seed(player, localTime);
        var random = new MondainRandom(seed);
        int first = random.Next(1, 200);
        int next = random.Next(1, 255);

        // Assert.
        seed.ShouldBe((ushort)(0x1234 + 2365));
        first.ShouldBe(42);
        next.ShouldBe(2);
    }
}
