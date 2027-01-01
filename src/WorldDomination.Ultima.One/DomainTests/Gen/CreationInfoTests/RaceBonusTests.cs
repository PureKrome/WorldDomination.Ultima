namespace WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests;

/// <summary>The character creation info catalog (enhancement 4, #175): every line is cited, and the preview math is GEN's allocation rules.</summary>
public sealed class RaceBonusTests
{
    [Fact]
    public void RaceBonus_GivenEachRaceAndClass_ShouldBeTheValuesTracedInGen()
    {
        // Arrange. Strength, Agility, Stamina, Charisma, Wisdom, Intelligence.
        int[][] races = [[0, 0, 0, 0, 0, 5], [0, 5, 0, 0, 0, 0], [5, 0, 0, 0, 0, 0], [-5, 0, 0, 0, 10, 0]];
        int[][] classes = [[10, 10, 0, 0, 0, 0], [0, 0, 0, 0, 10, 0], [0, 0, 0, 0, 0, 10], [0, 10, 0, 0, 0, 0]];

        // Act and assert.
        for (int i = 0; i < 4; i++)
        {
            CreationInfo.RaceBonus(i).ToArray().ShouldBe(races[i]);
            CreationInfo.ClassBonus(i).ToArray().ShouldBe(classes[i]);
        }
    }
}
