using WorldDomination.Ultima.One.Domain.Options;
using static WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests.OptionsDescriptorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Options.OptionDescriptorTests;

public sealed class TryNormalizeTests
{
    [Fact]
    public void TryNormalize_GivenAMismatchedValueType_ShouldRejectIt()
    {
        // Arrange.
        var sound = Sample().Options[2];

        // Act.
        bool legal = sound.TryNormalize(new OptionValue.Text("yes"), out _);

        // Assert.
        legal.ShouldBeFalse();
    }

    [Fact]
    public void TryNormalize_GivenAChoiceInAnotherCase_ShouldReturnTheDescriptorSpelling()
    {
        // Arrange.
        var video = Sample().Options[1];

        // Act.
        bool legal = video.TryNormalize(new OptionValue.Text("CGA"), out var normalized);

        // Assert.
        legal.ShouldBeTrue();
        normalized.ShouldBe(new OptionValue.Text("cga"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("relative/path")]
    public void TryNormalize_GivenAFolderThatIsNotAFullPath_ShouldRejectIt(string path)
    {
        // Arrange.
        var folder = Sample().Options[0];

        // Act.
        bool legal = folder.TryNormalize(new OptionValue.Text(path), out _);

        // Assert.
        legal.ShouldBeFalse();
    }

    [Fact]
    public void TryNormalize_GivenAFolderWithAnInvalidCharacter_ShouldRejectIt()
    {
        // Arrange.
        var folder = Sample().Options[0];
        string path = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "x")) + "\0";

        // Act.
        bool legal = folder.TryNormalize(new OptionValue.Text(path), out _);

        // Assert.
        legal.ShouldBeFalse();
    }
}
