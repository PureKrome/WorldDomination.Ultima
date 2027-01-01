namespace WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests;

/// <summary>The character creation info catalog (enhancement 4, #175): every line is cited, and the preview math is GEN's allocation rules.</summary>
public sealed class ForRaceTests
{
    [Theory]
    [InlineData(0, "1000:08e0")]
    [InlineData(1, "1000:08fa")]
    [InlineData(2, "1000:0914")]
    [InlineData(3, "1000:0933")]
    public void ForRace_GivenEachRace_ShouldCiteTheGenBonusAddress(int race, string address)
    {
        CreationInfo.ForRace(race)[0].Address.ShouldContain(address);
    }
}
