using System.Reflection;
using System.Text.Json.Serialization;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OptionsDescriptorTests
{
    internal static OptionsDescriptor Sample() => new()
    {
        SchemaVersion = 1,
        Game = "ultima1",
        Options =
        [
            new() { Id = "gameDirectory", Label = "Game directory", Kind = OptionKind.Folder, Scope = OptionScope.LauncherOnly },
            new()
            {
                Id = "video",
                Label = "Video",
                Kind = OptionKind.Choice,
                Scope = OptionScope.LiveWithReload,
                Default = new OptionValue.Text("ega"),
                Choices = [new() { Value = "cga", Label = "CGA" }, new() { Value = "ega", Label = "EGA" }]
            },
            new() { Id = "sound", Label = "Sound", Kind = OptionKind.Bool, Scope = OptionScope.Live, Default = new OptionValue.Bool(true) },
            new()
            {
                Id = "scale",
                Label = "Scale",
                Kind = OptionKind.Int,
                Scope = OptionScope.Live,
                Default = new OptionValue.Int(2),
                Min = 1,
                Max = 4
            }
        ]
    };

    private static IReadOnlyList<string> ErrorsOf(OptionsDescriptor descriptor)
    {
        var result = OptionsDescriptor.Parse(descriptor.ToJson());
        return result is DescriptorResult.Invalid invalid ? invalid.Errors : [];
    }

    [Fact]
    public void Parse_RoundTripOfValidDescriptor_KeepsEveryField()
    {
        // Arrange.
        var original = Sample();

        // Act.
        var result = OptionsDescriptor.Parse(original.ToJson());

        // Assert.
        var valid = result.ShouldBeOfType<DescriptorResult.Valid>().Descriptor;
        valid.SchemaVersion.ShouldBe(1);
        valid.Game.ShouldBe("ultima1");
        valid.Options.Count.ShouldBe(4);
        valid.Options[0].Default.ShouldBeNull();
        valid.Options[0].Scope.ShouldBe(OptionScope.LauncherOnly);
        valid.Options[1].Default.ShouldBe(new OptionValue.Text("ega"));
        valid.Options[1].Choices!.Select(choice => choice.Value).ShouldBe(["cga", "ega"]);
        valid.Options[1].Scope.ShouldBe(OptionScope.LiveWithReload);
        valid.Options[2].Default.ShouldBe(new OptionValue.Bool(true));
        valid.Options[3].Default.ShouldBe(new OptionValue.Int(2));
        valid.Options[3].Min.ShouldBe(1);
        valid.Options[3].Max.ShouldBe(4);
    }

    [Fact]
    public void ToJson_Descriptor_UsesCamelCaseNamesAndEnumWords()
    {
        // Arrange.
        var descriptor = Sample();

        // Act.
        string json = descriptor.ToJson();

        // Assert.
        json.ShouldContain("\"schemaVersion\": 1");
        json.ShouldContain("\"kind\": \"folder\"");
        json.ShouldContain("\"scope\": \"liveWithReload\"");
        json.ShouldContain("\"default\": \"ega\"");
    }

    [Fact]
    public void Parse_CommentsTrailingCommasAndUnknownProperties_AreAccepted()
    {
        // Arrange.
        const string Json = """
            {
              // A comment.
              "SchemaVersion": 1, "game": "g", "future": 5,
              "options": [ { "id": "a", "label": "A", "kind": "bool", "scope": "live", "default": false, "extra": [], }, ],
            }
            """;

        // Act.
        var result = OptionsDescriptor.Parse(Json);

        // Assert.
        result.ShouldBeOfType<DescriptorResult.Valid>().Descriptor.Find("A")!.Default.ShouldBe(new OptionValue.Bool(false));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ { "id": "a", "label": "A", "kind": "color", "scope": "live" } ] }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ { "id": "a", "label": "A", "kind": "bool", "scope": "never", "default": true } ] }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ { "id": "a", "label": "A", "kind": "int", "scope": "live", "default": 1.5 } ] }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ { "id": "a", "label": "A", "kind": "int", "scope": "live", "default": [] } ] }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": null }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ null ] }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ { "id": "a", "label": "A", "kind": "choice", "scope": "live", "default": "x", "choices": [ null ] } ] }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ { "id": "a", "label": "A", "scope": "live", "default": true } ] }""")]
    [InlineData("""{ "schemaVersion": 1, "game": "g", "options": [ { "id": "a", "label": "A", "kind": "bool", "default": true } ] }""")]
    public void Parse_UnreadableText_IsInvalid(string json)
    {
        // Arrange.

        // Act.
        var result = OptionsDescriptor.Parse(json);

        // Assert.
        result.ShouldBeOfType<DescriptorResult.Invalid>().Errors.ShouldNotBeEmpty();
    }

    [Fact]
    public void Validate_WrongVersionAndBlankGame_AreReported()
    {
        // Arrange.
        var descriptor = Sample() with { SchemaVersion = 2, Game = " " };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count.ShouldBe(2);
    }

    [Fact]
    public void Validate_DuplicateIdsIgnoringCase_AreReported()
    {
        // Arrange.
        var first = Sample().Options[2];
        var descriptor = Sample() with { Options = [first, first with { Id = "SOUND" }] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.ShouldContain(error => error.Contains("more than once", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_BlankIdOrLabel_AreReported()
    {
        // Arrange.
        var option = Sample().Options[2];
        var descriptor = Sample() with { Options = [option with { Id = "" }, option with { Label = "" }] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count.ShouldBe(2);
    }

    [Fact]
    public void Validate_NoDefaultOnNonFolder_IsReportedButFolderMayOmitIt()
    {
        // Arrange.
        var sound = Sample().Options[2] with { Default = null };
        var descriptor = Sample() with { Options = [Sample().Options[0], sound] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.ShouldHaveSingleItem().ShouldContain("sound");
    }

    [Fact]
    public void Validate_DefaultOfWrongTypeOrOutsideRange_IsReported()
    {
        // Arrange.
        var options = Sample().Options;
        var descriptor = Sample() with
        {
            Options =
            [
                options[2] with { Default = new OptionValue.Int(1) },
                options[3] with { Default = new OptionValue.Int(9) },
                options[1] with { Default = new OptionValue.Text("vga") },
                options[0] with { Default = new OptionValue.Text("relative") }
            ]
        };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count.ShouldBe(4);
    }

    [Fact]
    public void Validate_ChoiceDefaultInDifferentCase_IsNotLegal()
    {
        // Arrange.
        var descriptor = Sample() with { Options = [Sample().Options[1] with { Default = new OptionValue.Text("EGA") }] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.ShouldHaveSingleItem();
    }

    [Fact]
    public void Validate_BadChoices_AreReported()
    {
        // Arrange.
        var choice = Sample().Options[1];
        var descriptor = Sample() with
        {
            Options =
            [
                choice with { Id = "none", Choices = null },
                choice with { Id = "empty", Choices = [] },
                choice with { Id = "blank", Choices = [new() { Value = "", Label = "x" }, new() { Value = "ega", Label = "EGA" }] },
                choice with { Id = "dup", Choices = [new() { Value = "ega", Label = "EGA" }, new() { Value = "EGA", Label = "Again" }] }
            ]
        };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count(error => error.Contains("at least one choice", StringComparison.Ordinal)).ShouldBe(2);
        errors.ShouldContain(error => error.Contains("needs a value and a label", StringComparison.Ordinal));
        errors.ShouldContain(error => error.Contains("used more than once", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_BadRange_IsReported()
    {
        // Arrange.
        var scale = Sample().Options[3];
        var descriptor = Sample() with
        {
            Options = [scale with { Id = "noMin", Min = null }, scale with { Id = "noMax", Max = null }, scale with { Id = "flip", Min = 5, Max = 3 }]
        };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count(error => error.Contains("min", StringComparison.Ordinal)).ShouldBeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public void Validate_UnknownKindOrScopeValue_IsReported()
    {
        // Arrange.
        var sound = Sample().Options[2];
        var descriptor = Sample() with { Options = [sound with { Kind = (OptionKind)99 }, sound with { Id = "x", Scope = (OptionScope)99 }] };

        // Act.
        var errors = OptionsDescriptorValidator.Validate(descriptor);

        // Assert.
        errors.ShouldContain(error => error.Contains("kind", StringComparison.Ordinal));
        errors.ShouldContain(error => error.Contains("scope", StringComparison.Ordinal));
    }

    [Fact]
    public void Find_UnknownId_ReturnsNull()
    {
        // Arrange.
        var descriptor = Sample();

        // Act.
        var found = descriptor.Find("nope");

        // Assert.
        found.ShouldBeNull();
    }

    [Fact]
    public void TryNormalize_MismatchedValueType_IsRejected()
    {
        // Arrange.
        var sound = Sample().Options[2];

        // Act.
        bool legal = sound.TryNormalize(new OptionValue.Text("yes"), out _);

        // Assert.
        legal.ShouldBeFalse();
    }

    [Fact]
    public void TryNormalize_ChoiceInOtherCase_ReturnsDescriptorSpelling()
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
    public void TryNormalize_FolderThatIsNotAFullPath_IsRejected(string path)
    {
        // Arrange.
        var folder = Sample().Options[0];

        // Act.
        bool legal = folder.TryNormalize(new OptionValue.Text(path), out _);

        // Assert.
        legal.ShouldBeFalse();
    }

    [Fact]
    public void TryNormalize_FolderWithInvalidCharacter_IsRejected()
    {
        // Arrange.
        var folder = Sample().Options[0];
        string path = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "x")) + "\0";

        // Act.
        bool legal = folder.TryNormalize(new OptionValue.Text(path), out _);

        // Assert.
        legal.ShouldBeFalse();
    }

    [Fact]
    public void Shipped_Descriptor_IsValidAndEveryIdMapsToASettingsProperty()
    {
        // Arrange.
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, OptionsDescriptor.UltimaOneFileName));
        var names = typeof(GameSettings).GetProperties()
            .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Act.
        var result = OptionsDescriptor.Parse(json);

        // Assert.
        var descriptor = result.ShouldBeOfType<DescriptorResult.Valid>().Descriptor;
        descriptor.Game.ShouldBe("ultima1");
        descriptor.Options.Select(option => option.Id).ShouldBe(["gameDirectory", "video", "windowSize", "fullscreen", "scaling", "aspect", "volume", "mute", "dungeonMap", "mapReveals", "freeTurning", "keepLevelChanges", "questLog", "turnCount", "coordinates", "creationInfo"]);
        foreach (var option in descriptor.Options)
        {
            names.ShouldContain(option.Id);
        }

        descriptor.Find("gameDirectory")!.Scope.ShouldBe(OptionScope.LauncherOnly);
        descriptor.Find("video")!.Default.ShouldBe(new OptionValue.Text("ega"));
    }
}
