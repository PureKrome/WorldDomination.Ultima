using System.Reflection;
using System.Text.Json.Serialization;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Options;
using static WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests.OptionsDescriptorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorTests;

public sealed class ParseTests
{
    [Fact]
    public void Parse_GivenARoundTripOfAValidDescriptor_ShouldKeepEveryField()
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
    public void Parse_GivenCommentsTrailingCommasAndUnknownProperties_ShouldAcceptThem()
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
    public void Parse_GivenUnreadableText_ShouldBeInvalid(string json)
    {
        // Arrange.

        // Act.
        var result = OptionsDescriptor.Parse(json);

        // Assert.
        result.ShouldBeOfType<DescriptorResult.Invalid>().Errors.ShouldNotBeEmpty();
    }

    [Fact]
    public void Parse_GivenTheShippedDescriptor_ShouldBeValidAndMapEveryIdToASettingsProperty()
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
