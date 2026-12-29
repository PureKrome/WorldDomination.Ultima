using System.Text.RegularExpressions;
using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The character creation info catalog (enhancement 4, #175): every line is cited, and the preview math is GEN's allocation rules.</summary>
public sealed partial class CreationInfoTests
{
    private static readonly DateTimeOffset FixedTime = new(2000, 1, 1, 11, 47, 58, 379, TimeSpan.Zero);

    [GeneratedRegex(@"^(GEN|OUT|MONDAIN) 1000:[0-9a-f]{4}(, ((GEN|OUT|MONDAIN) )?1000:[0-9a-f]{4})*$")]
    private static partial Regex AddressShape();

    private static IEnumerable<CreationExplanation> Everything()
    {
        for (int i = 0; i < CreationInfo.AttributeCount; i++)
        {
            foreach (var line in CreationInfo.ForAttribute(i))
            {
                yield return line;
            }
        }

        for (int i = 0; i < CreationInfo.RaceCount; i++)
        {
            foreach (var line in CreationInfo.ForRace(i))
            {
                yield return line;
            }
        }

        for (int i = 0; i < CreationInfo.ClassCount; i++)
        {
            foreach (var line in CreationInfo.ForClass(i))
            {
                yield return line;
            }
        }

        for (int i = 0; i < CreationInfo.SexCount; i++)
        {
            foreach (var line in CreationInfo.ForSex(i))
            {
                yield return line;
            }
        }
    }

    [Fact]
    public void Catalog_EveryLine_CitesAListingAddressTheCodeAndTheDoc()
    {
        // Arrange.
        var lines = Everything().ToList();

        // Act and assert.
        lines.Count.ShouldBeGreaterThan(20);
        foreach (var line in lines)
        {
            line.Text.ShouldNotBeNullOrWhiteSpace();
            AddressShape().IsMatch(line.Address).ShouldBeTrue(line.Address);
            line.Code.ShouldNotBeNullOrWhiteSpace();
            line.Doc.ShouldStartWith("docs/ultima1/exe/");
        }
    }

    [Fact]
    public void Catalog_EveryAttributeRaceClassAndSexHasAtLeastOneTracedLine()
    {
        for (int i = 0; i < CreationInfo.AttributeCount; i++)
        {
            CreationInfo.ForAttribute(i).ShouldNotBeEmpty();
        }

        for (int i = 0; i < CreationInfo.RaceCount; i++)
        {
            CreationInfo.ForRace(i).ShouldNotBeEmpty();
        }

        for (int i = 0; i < CreationInfo.ClassCount; i++)
        {
            CreationInfo.ForClass(i).ShouldNotBeEmpty();
        }

        for (int i = 0; i < CreationInfo.SexCount; i++)
        {
            CreationInfo.ForSex(i).ShouldNotBeEmpty();
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void ForAttribute_UnknownIndex_ShowsNothing(int attribute)
    {
        CreationInfo.ForAttribute(attribute).ShouldBeEmpty();
        CreationInfo.ForRace(attribute + 10).ShouldBeEmpty();
        CreationInfo.ForClass(attribute + 10).ShouldBeEmpty();
        CreationInfo.ForSex(attribute + 10).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, "OUT 1000:0c9a")]
    [InlineData(1, "OUT 1000:0c8c")]
    [InlineData(2, "OUT 1000:880f")]
    [InlineData(3, "OUT 1000:680c")]
    [InlineData(4, "OUT 1000:199b")]
    [InlineData(5, "OUT 1000:6e2d")]
    public void ForAttribute_FirstLine_CitesTheTracedAddress(int attribute, string address)
    {
        CreationInfo.ForAttribute(attribute).ShouldContain(line => line.Address.Contains(address));
    }

    [Theory]
    [InlineData(0, "1000:08e0")]
    [InlineData(1, "1000:08fa")]
    [InlineData(2, "1000:0914")]
    [InlineData(3, "1000:0933")]
    public void ForRace_CitesTheGenBonusAddress(int race, string address)
    {
        CreationInfo.ForRace(race)[0].Address.ShouldContain(address);
    }

    [Theory]
    [InlineData(0, "1000:0b77")]
    [InlineData(1, "1000:0b9f")]
    [InlineData(2, "1000:0bb9")]
    [InlineData(3, "1000:0bd3")]
    public void ForClass_CitesTheGenBonusAddress(int characterClass, string address)
    {
        CreationInfo.ForClass(characterClass)[0].Address.ShouldContain(address);
    }

    [Fact]
    public void Bonuses_AreTheValuesTracedInGen()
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

    [Fact]
    public void Names_AreTheGenLabelsWithoutTheDotLeaders()
    {
        Enumerable.Range(0, 6).Select(CreationInfo.AttributeName).ShouldBe(["Strength", "Agility", "Stamina", "Charisma", "Wisdom", "Intelligence"]);
        CreationInfo.RaceChoice(3).ShouldBe("d) Bobbit");
        CreationInfo.ClassChoice(0).ShouldBe("a) Fighter");
    }

    [Fact]
    public void Resulting_NoChoice_ReturnsACopyOfTheAttributes()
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
    public void Resulting_MatchesWhatGenCreationDoesAfterTheSameChoices(int race, int characterClass)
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
    public void Resulting_BobbitStrengthAtTheFloor_IsFiveAsInGen()
    {
        // Arrange. GEN subtracts 5 straight from the allocated Strength of 10 (1000:0933), below the allocation floor.
        int[] floor = [10, 10, 10, 10, 10, 10];

        // Act and assert.
        CreationInfo.Resulting(floor, 3, null)[0].ShouldBe(5);
        CreationInfo.Resulting(floor, 3, null)[4].ShouldBe(20);
    }

    [Fact]
    public void Resulting_BonusesAreNotCappedByTheAllocationCap()
    {
        // Arrange. The allocation stops at 25, the bonuses do not (GEN.EXE.md: "Bonuses are not capped by allocation").
        int[] full = [25, 25, 10, 10, 10, 10];

        // Act and assert.
        CreationInfo.Resulting(full, 2, 0).Take(2).ShouldBe([40, 35]);
    }

    private static void Press(GenCreation creation, char key, int times)
    {
        for (int i = 0; i < times; i++)
        {
            creation.PressKey(key).ShouldBeTrue();
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
