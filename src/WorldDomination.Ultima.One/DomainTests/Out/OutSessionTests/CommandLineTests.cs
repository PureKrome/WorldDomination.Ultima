using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutVerbatimFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </summary>
public sealed class CommandLineTests
{
    [Fact]
    public void CommandLine_GivenNoisePassAndAnUnknownKey_ShouldBeTheDosWords()
    {
        // Arrange.
        var session = Start(Player(0, owned: 0, ShortMonster, hits: 1, objects: 0));

        // Act and assert. 58bd: DS:0d05 and DS:0d0c or DS:0d0f; 16c1 and 16c6 for Space and an unknown key.
        session.ToggleSound().ShouldBe(false);
        session.CommandLine.ShouldBe(OutText.Noise + OutText.NoiseOff);
        session.ToggleSound().ShouldBe(true);
        session.CommandLine.ShouldBe(OutText.Noise + OutText.NoiseOn);
        session.Pass().ShouldBeTrue();
        session.CommandLine.ShouldBe(OutText.PassWord);
        session.UnknownKey('?').ShouldBeTrue();
        session.CommandLine.ShouldBe(OutText.Huh);
        session.StatusLabels.ShouldBe(["Hits:", "Food:", "Exp.:", "Coin:"]);
    }
}
