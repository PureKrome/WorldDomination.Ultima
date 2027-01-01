using System.Text.Json;
using WorldDomination.Ultima.One.Domain.Options;
using static WorldDomination.Ultima.Launcher.DomainTests.Options.OptionsMenuTests.OptionsMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Options.OptionsMenuTests;

public sealed class SetTests
{
    [Fact]
    public void Set_GivenEachChange_ShouldWriteItAtOnceAndKeepUnknownKeys()
    {
        // Arrange.
        using var rig = new Rig(settings: """{ "future": { "a": 1 }, "other": "keep" }""");
        var menu = rig.Load();

        // Act.
        var first = menu.Set("video", new OptionValue.Text("tandy"));
        string afterFirst = rig.Text();
        var second = menu.Set("sound", new OptionValue.Bool(false));
        string afterSecond = rig.Text();

        // Assert.
        first.ShouldBeOfType<SaveResult.Saved>();
        second.ShouldBeOfType<SaveResult.Saved>();
        afterFirst.ShouldContain("\"video\": \"tandy\"");
        afterFirst.ShouldNotContain("sound");
        afterSecond.ShouldContain("\"video\": \"tandy\"");
        afterSecond.ShouldContain("\"sound\": false");
        afterSecond.ShouldContain("\"future\"");
        afterSecond.ShouldContain("\"other\": \"keep\"");
        menu.ValueOf("video").ShouldBe(new OptionValue.Text("tandy"));
        rig.Load().ValueOf("sound").ShouldBe(new OptionValue.Bool(false));
    }

    [Fact]
    public void Set_GivenTheDefaultValue_ShouldWriteNoValueAndRemoveAnEarlierOne()
    {
        // Arrange.
        using var rig = new Rig(settings: """{ "video": "cga", "other": 1 }""");
        var menu = rig.Load();

        // Act.
        var result = menu.Set("video", new OptionValue.Text("EGA"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Text().ShouldNotContain("video");
        rig.Text().ShouldContain("\"other\": 1");
        menu.ValueOf("video").ShouldBe(new OptionValue.Text("ega"));
    }

    [Fact]
    public void Set_GivenTheDefaultAndNoFile_ShouldWriteNoVideoValue()
    {
        // Arrange.
        using var rig = new Rig();
        var menu = rig.Load();

        // Act.
        menu.Set("video", new OptionValue.Text("ega")).ShouldBeOfType<SaveResult.Saved>();

        // Assert.
        (File.Exists(rig.SettingsPath) ? rig.Text() : string.Empty).ShouldNotContain("video");
    }

    [Fact]
    public void Set_GivenAFolderThenNull_ShouldStoreThePathThenRemoveIt()
    {
        // Arrange.
        using var rig = new Rig();
        var menu = rig.Load();
        string folder = rig.Temp("game");

        // Act and assert.
        menu.Set("gameDirectory", new OptionValue.Text(folder)).ShouldBeOfType<SaveResult.Saved>();
        rig.Text().ShouldContain("gameDirectory");
        menu.ValueOf("gameDirectory").ShouldBe(new OptionValue.Text(folder));
        rig.Settings.Read().GameDirectory.ShouldBe(folder);
        menu.Set("gameDirectory", null).ShouldBeOfType<SaveResult.Saved>();
        rig.Text().ShouldNotContain("gameDirectory");
        menu.ValueOf("gameDirectory").ShouldBeNull();
    }

    [Fact]
    public void Set_GivenAnIllegalValueOrUnknownOption_ShouldFailAndChangeNothing()
    {
        // Arrange.
        using var rig = new Rig(settings: """{ "video": "cga" }""");
        var menu = rig.Load();

        // Act.
        var badChoice = menu.Set("video", new OptionValue.Text("vga"));
        var badFolder = menu.Set("gameDirectory", new OptionValue.Text("relative"));
        var unknown = menu.Set("nope", new OptionValue.Bool(true));

        // Assert.
        badChoice.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldContain("Video adapter");
        badFolder.ShouldBeOfType<SaveResult.Failed>();
        unknown.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldContain("nope");
        menu.ValueOf("video").ShouldBe(new OptionValue.Text("cga"));
        rig.Text().ShouldContain("\"video\": \"cga\"");
    }

    [Fact]
    public void Set_GivenAnUnreadableSettingsFile_ShouldFailAndLeaveItAlone()
    {
        // Arrange.
        using var rig = new Rig(settings: "{ not json");
        var menu = rig.Load();

        // Act.
        var result = menu.Set("video", new OptionValue.Text("cga"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        rig.Text().ShouldBe("{ not json");
        menu.ValueOf("video").ShouldBe(new OptionValue.Text("ega"));
    }

    [Fact]
    public async Task Set_GivenManyQuickChanges_ShouldKeepAllOfThem()
    {
        // Arrange.
        using var rig = new Rig();
        var menu = rig.Load();

        // Act.
        await Task.WhenAll(
            Task.Run(() => menu.Set("video", new OptionValue.Text("cga"))),
            Task.Run(() => menu.Set("sound", new OptionValue.Bool(false))),
            Task.Run(() => menu.Set("scale", new OptionValue.Int(3))),
            Task.Run(() => menu.Set("gameDirectory", new OptionValue.Text(rig.Temp("g")))));

        // Assert.
        var reloaded = rig.Load();
        reloaded.ValueOf("video").ShouldBe(new OptionValue.Text("cga"));
        reloaded.ValueOf("sound").ShouldBe(new OptionValue.Bool(false));
        reloaded.ValueOf("scale").ShouldBe(new OptionValue.Int(3));
        reloaded.ValueOf("gameDirectory").ShouldBe(new OptionValue.Text(rig.Temp("g")));
    }

    [Fact]
    public void Set_GivenAnUltimaTwoSwitchChange_ShouldWriteItToThePortsSettingsKeepTheOtherKeysAndRemoveItWhenOff()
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
    public void Set_GivenAnUltimaTwoDisplayChoice_ShouldWriteItsTextAndRemoveItWhenTheDefaultIsChosen()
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
    public void Set_GivenAnUltimaTwoUnreadableSettingsFile_ShouldNeverOverwriteIt()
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
