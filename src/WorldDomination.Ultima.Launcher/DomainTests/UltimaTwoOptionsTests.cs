using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Options;
using TwoDisplay = WorldDomination.Ultima.Two.Domain.Launcher.DisplaySettings;
using TwoSettings = WorldDomination.Ultima.Two.Domain.Launcher.GameSettings;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class UltimaTwoOptionsTests
{
    [Fact]
    public void Descriptor_IsValid_AndEverySwitchIsOffExceptSteadySound_AndEveryChoiceIsTheFaithfulLook()
    {
        // Act.
        var parsed = OptionsDescriptor.Parse(UltimaTwoOptions.Descriptor.ToJson());

        // Assert.
        var valid = parsed.ShouldBeOfType<DescriptorResult.Valid>();
        var switches = valid.Descriptor.Options.Where(option => option.Kind == OptionKind.Bool).ToList();
        switches.ShouldAllBe(option => Equals(option.Default, new OptionValue.Bool(option.Id == "steadySound")));
        valid.Descriptor.Options.Where(option => option.Kind == OptionKind.Choice).OrderBy(option => option.Id, StringComparer.Ordinal).Select(option => (option.Id, option.Default))
            .ShouldBe([("aspect", new OptionValue.Text("4:3")), ("scaling", new OptionValue.Text("fit")), ("windowSize", new OptionValue.Text("3x"))]);
        valid.Descriptor.Options.ShouldAllBe(option => option.Kind == OptionKind.Bool || option.Kind == OptionKind.Choice);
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
    public void DisplayChoices_AreExactlyTheValuesThePortReads_AndTheDefaultsAreThePortsDefaults()
    {
        // Arrange.
        var options = UltimaTwoOptions.Descriptor.Options.ToDictionary(option => option.Id);
        var faithful = new TwoDisplay();

        // Act and assert: every listed value is read back as itself, and the listed default is what the port uses with no setting.
        options["windowSize"].Choices!.Select(choice => choice.Value)
            .ShouldBe(Enumerable.Range(TwoDisplay.MinimumScale, TwoDisplay.MaximumScale - TwoDisplay.MinimumScale + 1).Select(scale => TwoDisplay.FromText($"{scale}x", null, null, null).WindowSizeText));
        options["scaling"].Choices!.Select(choice => TwoDisplay.FromText(null, null, choice.Value, null).ScalingText).ShouldBe(options["scaling"].Choices!.Select(choice => choice.Value));
        options["aspect"].Choices!.Select(choice => TwoDisplay.FromText(null, null, null, choice.Value).AspectText).ShouldBe(options["aspect"].Choices!.Select(choice => choice.Value));
        options["windowSize"].Default.ShouldBe(new OptionValue.Text(faithful.WindowSizeText));
        options["scaling"].Default.ShouldBe(new OptionValue.Text(faithful.ScalingText));
        options["aspect"].Default.ShouldBe(new OptionValue.Text(faithful.AspectText));
        options["fullscreen"].Default.ShouldBe(new OptionValue.Bool(faithful.Fullscreen));
    }

    [Fact]
    public void Menu_ChoosingADisplayChoice_WritesItsText_AndChoosingTheDefaultRemovesIt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("two", "settings.json");
        var menu = OptionsMenu.ForDescriptor(UltimaTwoOptions.Descriptor, new SettingsFile(path));
        menu.ValueOf("windowSize").ShouldBe(new OptionValue.Text("3x"));

        // Act.
        var size = menu.Set("windowSize", new OptionValue.Text("4x"));
        var fullscreen = menu.Set("fullscreen", new OptionValue.Bool(true));
        var square = menu.Set("aspect", new OptionValue.Text("square"));
        var badValue = menu.Set("scaling", new OptionValue.Text("stretch"));

        // Assert.
        size.ShouldBeOfType<SaveResult.Saved>();
        fullscreen.ShouldBeOfType<SaveResult.Saved>();
        square.ShouldBeOfType<SaveResult.Saved>();
        badValue.ShouldBeOfType<SaveResult.Failed>();
        using (var json = JsonDocument.Parse(File.ReadAllText(path)))
        {
            json.RootElement.GetProperty("windowSize").GetString().ShouldBe("4x");
            json.RootElement.GetProperty("fullscreen").GetBoolean().ShouldBeTrue();
            json.RootElement.GetProperty("aspect").GetString().ShouldBe("square");
            json.RootElement.TryGetProperty("scaling", out _).ShouldBeFalse();
        }

        menu.Set("windowSize", new OptionValue.Text("3x")).ShouldBeOfType<SaveResult.Saved>();
        using var after = JsonDocument.Parse(File.ReadAllText(path));
        after.RootElement.TryGetProperty("windowSize", out _).ShouldBeFalse();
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
