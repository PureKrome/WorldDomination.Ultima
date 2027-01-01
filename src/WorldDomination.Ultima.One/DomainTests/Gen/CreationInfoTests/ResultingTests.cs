using static WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests.CreationInfoFixture;

namespace WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests;

/// <summary>The character creation info catalog (enhancement 4, #175): every line is cited, and the preview math is GEN's allocation rules.</summary>
public sealed class ResultingTests
{
    [Fact]
    public void Resulting_GivenNoChoice_ShouldReturnACopyOfTheAttributes()
    {
        // Arrange.
        int[] attributes = [12, 11, 10, 10, 13, 14];

        // Act.
        int[] result = CreationInfo.Resulting(attributes, null, null);
        result[0] = 99;

        // Assert.
        result.Skip(1).ShouldBe([11, 10, 10, 13, 14]);
        attributes[0].ShouldBe(12);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(3, 0)]
    [InlineData(2, 3)]
    [InlineData(0, 2)]
    public void Resulting_GivenTheSameChoicesAsGenCreation_ShouldMatchWhatGenCreationDoes(int race, int characterClass)
    {
        // Arrange. A spread allocation that spends all 30 points: Strength 25, Agility 15, Wisdom 20 (15 + 5 + 10 = 30).
        var creation = new GenCreation(new FixedClock(FixedTime));
        creation.Begin(1);
        Press(creation, GenCreation.Right, 15);
        creation.PressKey(GenCreation.Down);
        Press(creation, GenCreation.Right, 5);
        creation.PressKey(GenCreation.Down);
        creation.PressKey(GenCreation.Down);
        creation.PressKey(GenCreation.Down);
        Press(creation, GenCreation.Right, 10);
        creation.PressKey(' ').ShouldBeTrue();
        int[] allocated = creation.Attributes.ToArray();
        creation.PointsRemaining.ShouldBe(0);

        // Act.
        int[] raceOnly = CreationInfo.Resulting(allocated, race, null);
        creation.PressKey((char)('a' + race));
        int[] afterRace = creation.Attributes.ToArray();
        int[] both = CreationInfo.Resulting(afterRace, null, characterClass);
        creation.PressKey('a');
        creation.PressKey((char)('a' + characterClass));
        int[] afterClass = creation.Attributes.ToArray();

        // Assert.
        afterRace.ShouldBe(raceOnly);
        afterClass.ShouldBe(both);
        afterClass.ShouldBe(CreationInfo.Resulting(allocated, race, characterClass));
    }

    [Fact]
    public void Resulting_GivenBobbitStrengthAtTheFloor_ShouldBeFiveAsInGen()
    {
        // Arrange. GEN subtracts 5 straight from the allocated Strength of 10 (1000:0933), below the allocation floor.
        int[] floor = [10, 10, 10, 10, 10, 10];

        // Act and assert.
        CreationInfo.Resulting(floor, 3, null)[0].ShouldBe(5);
        CreationInfo.Resulting(floor, 3, null)[4].ShouldBe(20);
    }

    [Fact]
    public void Resulting_GivenFullAttributes_ShouldNotCapTheBonusesByTheAllocationCap()
    {
        // Arrange. The allocation stops at 25, the bonuses do not (GEN.EXE.md: "Bonuses are not capped by allocation").
        int[] full = [25, 25, 10, 10, 10, 10];

        // Act and assert.
        CreationInfo.Resulting(full, 2, 0).Take(2).ShouldBe([40, 35]);
    }
}
