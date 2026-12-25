using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Options;
using TwoSettings = WorldDomination.Ultima.Two.Domain.Launcher.GameSettings;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class UltimaTwoOptionsTests
{
    [Fact]
    public void Descriptor_IsValid_AndEveryOptionIsAnOffSwitch()
    {
        // Act.
        var parsed = OptionsDescriptor.Parse(UltimaTwoOptions.Descriptor.ToJson());

        // Assert.
        var valid = parsed.ShouldBeOfType<DescriptorResult.Valid>();
        valid.Descriptor.Options.ShouldAllBe(option => option.Kind == OptionKind.Bool && Equals(option.Default, new OptionValue.Bool(false)));
    }

    [Fact]
    public void Descriptor_HasExactlyTheSwitchesTheGameSaves()
    {
        // Arrange: every setting of the port except the folder and the video adapter is a switch.
        var gameKeys = typeof(TwoSettings).GetProperties()
            .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name)
            .Where(name => name is not ("gameDirectory" or "video"))
            .Order();

        // Act and assert.
        UltimaTwoOptions.Descriptor.Options.Select(option => option.Id).Order().ShouldBe(gameKeys);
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
