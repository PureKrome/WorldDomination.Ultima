using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class EffectiveSettingsTests
{
    private static string Folder(string name) => Path.GetFullPath(Path.Combine(Path.GetTempPath(), name));

    private static EffectiveSettings Resolve(string? file, params (string Id, OptionValue Value)[] commandLine) =>
        EffectiveSettings.Resolve(
            OptionsDescriptorTests.Sample(),
            file,
            commandLine.ToDictionary(pair => pair.Id, pair => pair.Value));

    [Fact]
    public void Resolve_NoFileNoCommandLine_UsesFaithfulDefaults()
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
    public void Resolve_FileValues_OverrideDefaults()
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
    public void Resolve_FileNamesInOtherCaseAndWithComments_AreRead()
    {
        // Arrange.
        const string Json = """
            {
              // The player's choice.
              "VIDEO": "Tandy",
            }
            """;
        var descriptor = OptionsDescriptorTests.Sample() with
        {
            Options = [OptionsDescriptorTests.Sample().Options[1] with { Choices = [new() { Value = "tandy", Label = "Tandy" }, new() { Value = "ega", Label = "EGA" }] }]
        };

        // Act.
        var settings = EffectiveSettings.Resolve(descriptor, Json, null);

        // Assert.
        settings.GetText("video").ShouldBe("tandy");
    }

    [Fact]
    public void Resolve_CommandLine_BeatsFileAndDefault()
    {
        // Arrange.
        const string Json = """{ "video": "cga" }""";

        // Act.
        var settings = Resolve(Json, ("video", new OptionValue.Text("EGA")));

        // Assert.
        settings["video"].ShouldBe(new EffectiveOption(new OptionValue.Text("ega"), OptionSource.CommandLine));
    }

    [Fact]
    public void Resolve_CommandLineDoesNotChangeTheFile()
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
    public void Resolve_InvalidFileValues_FallBackToDefaults(string json)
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
    public void Resolve_InvalidCommandLine_IsSkippedForTheFileValue()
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
    public void Resolve_FileThatIsNotAnObject_UsesDefaultsAndSaysSo(string text)
    {
        // Arrange.

        // Act.
        var settings = Resolve(text);

        // Assert.
        settings.FileUnreadable.ShouldBeTrue();
        settings.GetText("video").ShouldBe("ega");
    }

    [Fact]
    public void Get_WrongKindOrUnknownId_Throws()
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
