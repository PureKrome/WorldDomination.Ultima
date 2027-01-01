using static WorldDomination.Ultima.One.DomainTests.Saves.SlotCharacterTests.SlotSummaryTestsBase;

namespace WorldDomination.Ultima.One.DomainTests.Saves.SlotCharacterTests;

/// <summary>The read-only save slot decoding (#163): synthetic records only, in temp folders.</summary>
public sealed class IsAliveTests
{
    [Theory]
    [InlineData(0, 10, false)]
    [InlineData(10, 0, false)]
    [InlineData(-1, 10, false)]
    [InlineData(1, 1, true)]
    public void IsAlive_GivenHitPointsAndFood_ShouldFollowTheGamesDeathTest(int hitPoints, int food, bool alive)
    {
        // Arrange.
        byte[] bytes = Record();
        Set(bytes, 0x16, hitPoints);
        Set(bytes, 0x28, food);

        // Act.
        var character = SlotCharacter.Decode(bytes)!;

        // Assert.
        character.IsAlive.ShouldBe(alive);
    }
}
