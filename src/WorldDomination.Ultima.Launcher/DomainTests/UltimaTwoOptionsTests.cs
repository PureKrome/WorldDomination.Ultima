using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.Two.Domain.Display;
using TwoSettings = WorldDomination.Ultima.Two.Domain.Launcher.GameSettings;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class UltimaTwoOptionsTests
{
    [Fact]
    public void Descriptor_IsValid_AndEveryOptionStartsAtThePortsDefault()
    {
        // Act.
        var parsed = OptionsDescriptor.Parse(UltimaTwoOptions.Descriptor.ToJson());

        // Assert.
        var valid = parsed.ShouldBeOfType<DescriptorResult.Valid>();
        valid.Descriptor.Options.Where(option => option.Kind == OptionKind.Bool).ShouldAllBe(option => Equals(option.Default, new OptionValue.Bool(false)));
        valid.Descriptor.Options.Select(option => option.Kind).ShouldAllBe(kind => kind == OptionKind.Bool || kind == OptionKind.Choice);
    }

    [Fact]
    public void Descriptor_HasExactlyTheOptionsTheGameSaves()
    {
        // Arrange: every setting of the port except the folder and the video adapter is an option.
        var gameKeys = typeof(TwoSettings).GetProperties()
            .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name)
            .Where(name => name is not ("gameDirectory" or "video"))
            .Order();

        // Act and assert.
        UltimaTwoOptions.Descriptor.Options.Select(option => option.Id).Order().ShouldBe(gameKeys);
    }


    [Fact]
    public void Descriptor_EveryChoiceIsAValueThePortAccepts_AndTheDefaultsAreThePortsOwn()
    {
        // Arrange: the port keeps a choice only when it is one of its own values, so a value it does not know would silently fall back.
        var accepted = new Dictionary<string, IReadOnlyList<string>>
        {
            ["windowSize"] = GameDisplay.WindowSizes,
            ["scaling"] = GameDisplay.ScalingModes,
            ["aspect"] = GameDisplay.Aspects,
        };
        var defaults = new Dictionary<string, string>
        {
            ["windowSize"] = new GameDisplay().WindowSize,
            ["scaling"] = new GameDisplay().Scaling,
            ["aspect"] = new GameDisplay().Aspect,
        };
        var choices = UltimaTwoOptions.Descriptor.Options.Where(option => option.Kind == OptionKind.Choice).ToList();

        // Act and assert.
        choices.Select(option => option.Id).Order().ShouldBe(accepted.Keys.Order());
        foreach (var option in choices)
        {
            option.Choices!.Select(choice => choice.Value).ShouldBe(accepted[option.Id]);
            option.Default.ShouldBe(new OptionValue.Text(defaults[option.Id]));
            option.Choices!.ShouldAllBe(choice => choice.Label.Length > 0);
        }

        UltimaTwoOptions.Descriptor.Options.Single(option => option.Id == "fullscreen").Default.ShouldBe(new OptionValue.Bool(new GameDisplay().Fullscreen));
        UltimaTwoOptions.Descriptor.Options.Where(option => option.Id is "windowSize" or "fullscreen" or "scaling" or "aspect").ShouldAllBe(option => option.Scope == OptionScope.Live);
    }

    [Fact]
    public void Menu_SettingAChoice_WritesItAsText_ThePortReadsIt_AndTheDefaultRemovesIt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        var menu = OptionsMenu.ForDescriptor(UltimaTwoOptions.Descriptor, new SettingsFile(path));
        menu.ValueOf("windowSize").ShouldBe(new OptionValue.Text("3x"));

        // Act.
        var saved = menu.Set("windowSize", new OptionValue.Text("4x"));
        var bad = menu.Set("windowSize", new OptionValue.Text("9x"));
        string written = File.ReadAllText(path);
        var back = menu.Set("windowSize", new OptionValue.Text("3x"));

        // Assert.
        saved.ShouldBeOfType<SaveResult.Saved>();
        bad.ShouldBeOfType<SaveResult.Failed>();
        TwoSettings.TryParse(written)!.WindowSize.ShouldBe("4x");
        back.ShouldBeOfType<SaveResult.Saved>();
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        json.RootElement.TryGetProperty("windowSize", out _).ShouldBeFalse();
    }
    [Fact]
    public void Menu_SettingASwitch_WritesItToThePortsSettings_KeepingTheOtherKeys_AndOffRemovesIt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("two", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """{ "gameDirectory": "C:\\Games\\U2", "showMaps": true }""");
        var menu = OptionsMenu.ForDescriptor(UltimaTwoOptions.Descriptor, new SettingsFile(path));
        menu.ValueOf("showMaps").ShouldBe(new OptionValue.Bool(true));
        menu.ValueOf("fixRaceShift").ShouldBe(new OptionValue.Bool(false));

        // Act.
        var on = menu.Set("fixRaceShift", new OptionValue.Bool(true));
        var off = menu.Set("showMaps", new OptionValue.Bool(false));

        // Assert.
        on.ShouldBeOfType<SaveResult.Saved>();
        off.ShouldBeOfType<SaveResult.Saved>();
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        json.RootElement.GetProperty("fixRaceShift").GetBoolean().ShouldBeTrue();
        json.RootElement.GetProperty("gameDirectory").GetString().ShouldBe("C:\\Games\\U2");
        json.RootElement.TryGetProperty("showMaps", out _).ShouldBeFalse();
    }

    [Fact]
    public void Menu_AnUnreadableSettingsFile_IsNeverOverwritten()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ not json");
        var menu = OptionsMenu.ForDescriptor(UltimaTwoOptions.Descriptor, new SettingsFile(path));

        // Act.
        var result = menu.Set("fixRaceShift", new OptionValue.Bool(true));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(path).ShouldBe("{ not json");
    }
}
