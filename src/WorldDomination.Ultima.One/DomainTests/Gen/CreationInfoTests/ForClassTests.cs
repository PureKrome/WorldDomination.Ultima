namespace WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests;

/// <summary>The character creation info catalog (enhancement 4, #175): every line is cited, and the preview math is GEN's allocation rules.</summary>
public sealed class ForClassTests
{
    [Theory]
    [InlineData(0, "1000:0b77")]
    [InlineData(1, "1000:0b9f")]
    [InlineData(2, "1000:0bb9")]
    [InlineData(3, "1000:0bd3")]
    public void ForClass_GivenEachClass_ShouldCiteTheGenBonusAddress(int characterClass, string address)
    {
        CreationInfo.ForClass(characterClass)[0].Address.ShouldContain(address);
    }
}
