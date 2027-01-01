namespace WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests;

/// <summary>The character creation info catalog (enhancement 4, #175): every line is cited, and the preview math is GEN's allocation rules.</summary>
public sealed class AttributeNameTests
{
    [Fact]
    public void AttributeName_GivenEachAttribute_ShouldBeTheGenLabelWithoutTheDotLeaders()
    {
        Enumerable.Range(0, 6).Select(CreationInfo.AttributeName).ShouldBe(["Strength", "Agility", "Stamina", "Charisma", "Wisdom", "Intelligence"]);
        CreationInfo.RaceChoice(3).ShouldBe("d) Bobbit");
        CreationInfo.ClassChoice(0).ShouldBe("a) Fighter");
    }
}
