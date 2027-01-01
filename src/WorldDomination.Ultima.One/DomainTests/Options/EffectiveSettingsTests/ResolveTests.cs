using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests;
using static WorldDomination.Ultima.One.DomainTests.Options.EffectiveSettingsTests.EffectiveSettingsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Options.EffectiveSettingsTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenNoFileAndNoCommandLine_ShouldUseFaithfulDefaults()
    {
        // Arrange.

        // Act.
        var settings = Resolve(null);

        // Assert.
        settings["video"].ShouldBe(new EffectiveOption(new OptionValue.Text("ega"), OptionSource.Default));
        settings.GetText("video").ShouldBe("ega");
        settings.GetBool("sound").ShouldBeTrue();
        settings.GetInt("scale").ShouldBe(2);
        settings.GetText("gameDirectory").ShouldBeNull();
        settings.FileUnreadable.ShouldBeFalse();
    }

    [Fact]
    public void Resolve_GivenFileValues_ShouldOverrideDefaults()
    {
        // Arrange.
        string directory = Folder("u1").Replace("\\", "\\\\", StringComparison.Ordinal);
        string json = $$"""{ "video": "cga", "sound": false, "scale": 3, "gameDirectory": "{{directory}}" }""";

        // Act.
        var settings = Resolve(json);

        // Assert.
        settings["video"].Source.ShouldBe(OptionSource.File);
        settings.GetText("video").ShouldBe("cga");
        settings.GetBool("sound").ShouldBeFalse();
        settings.GetInt("scale").ShouldBe(3);
        settings.GetText("gameDirectory").ShouldBe(Folder("u1"));
    }

    [Fact]
    public void Resolve_GivenFileNamesInOtherCaseAndWithComments_ShouldReadThem()
    {
        // Arrange.
        const string Json = """
            {
              // The player's choice.
              "VIDEO": "Tandy",
            }
            """;
        var descriptor = OptionsDescriptorFixture.Sample() with
        {
            Options = [OptionsDescriptorFixture.Sample().Options[1] with { Choices = [new() { Value = "tandy", Label = "Tandy" }, new() { Value = "ega", Label = "EGA" }] }]
        };

        // Act.
        var settings = EffectiveSettings.Resolve(descriptor, Json, null);

        // Assert.
        settings.GetText("video").ShouldBe("tandy");
    }

    [Fact]
    public void Resolve_GivenACommandLineValue_ShouldBeatTheFileAndDefault()
    {
        // Arrange.
        const string Json = """{ "video": "cga" }""";

        // Act.
        var settings = Resolve(Json, ("video", new OptionValue.Text("EGA")));

        // Assert.
        settings["video"].ShouldBe(new EffectiveOption(new OptionValue.Text("ega"), OptionSource.CommandLine));
    }

    [Fact]
    public void Resolve_GivenACommandLineValue_ShouldNotChangeTheFile()
    {
        // Arrange.
        const string Json = """{ "video": "cga" }""";

        // Act.
        var withFlag = Resolve(Json, ("video", new OptionValue.Text("ega")));
        var withoutFlag = Resolve(Json);

        // Assert.
        withFlag.GetText("video").ShouldBe("ega");
        withoutFlag.GetText("video").ShouldBe("cga");
    }

    [Theory]
    [InlineData("""{ "video": "vga", "sound": "yes", "scale": 9, "gameDirectory": "relative" }""")]
    [InlineData("""{ "video": 3, "sound": 1, "scale": 1.5, "gameDirectory": true }""")]
    [InlineData("""{ "video": null, "sound": [], "scale": {}, "gameDirectory": "" }""")]
    public void Resolve_GivenInvalidFileValues_ShouldFallBackToDefaults(string json)
    {
        // Arrange.

        // Act.
        var settings = Resolve(json);

        // Assert.
        settings["video"].ShouldBe(new EffectiveOption(new OptionValue.Text("ega"), OptionSource.Default));
        settings["sound"].Source.ShouldBe(OptionSource.Default);
        settings["scale"].Source.ShouldBe(OptionSource.Default);
        settings["gameDirectory"].ShouldBe(new EffectiveOption(null, OptionSource.Default));
        settings.FileUnreadable.ShouldBeFalse();
    }

    [Fact]
    public void Resolve_GivenAnInvalidCommandLineValue_ShouldSkipItForTheFileValue()
    {
        // Arrange.
        const string Json = """{ "video": "cga" }""";

        // Act.
        var settings = Resolve(Json, ("video", new OptionValue.Text("vga")));

        // Assert.
        settings["video"].ShouldBe(new EffectiveOption(new OptionValue.Text("cga"), OptionSource.File));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1, 2]")]
    [InlineData("")]
    public void Resolve_GivenAFileThatIsNotAnObject_ShouldUseDefaultsAndSaySo(string text)
    {
        // Arrange.

        // Act.
        var settings = Resolve(text);

        // Assert.
        settings.FileUnreadable.ShouldBeTrue();
        settings.GetText("video").ShouldBe("ega");
    }
}
