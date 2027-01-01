using static WorldDomination.Ultima.One.DomainTests.Options.EffectiveSettingsTests.EffectiveSettingsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Options.EffectiveSettingsTests;

public sealed class GetBoolTests
{
    [Fact]
    public void GetBool_GivenTheWrongKindOrAnUnknownId_ShouldThrow()
    {
        // Arrange.
        var settings = Resolve(null);

        // Act.
        var wrongBool = Record.Exception(() => settings.GetBool("video"));
        var wrongInt = Record.Exception(() => settings.GetInt("sound"));
        var wrongText = Record.Exception(() => settings.GetText("scale"));
        var unknown = Record.Exception(() => settings["nope"]);

        // Assert.
        wrongBool.ShouldBeOfType<InvalidOperationException>();
        wrongInt.ShouldBeOfType<InvalidOperationException>();
        wrongText.ShouldBeOfType<InvalidOperationException>();
        unknown.ShouldBeOfType<KeyNotFoundException>();
    }
}
