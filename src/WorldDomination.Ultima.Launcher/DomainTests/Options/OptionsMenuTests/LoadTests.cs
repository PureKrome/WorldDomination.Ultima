using WorldDomination.Ultima.One.Domain.Options;
using static WorldDomination.Ultima.Launcher.DomainTests.Options.OptionsMenuTests.OptionsMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Options.OptionsMenuTests;

public sealed class LoadTests
{
    [Fact]
    public void Load_GivenNoSettingsFile_ShouldShowTheDescriptorDefaults()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var menu = rig.Load();

        // Assert.
        menu.DisabledReason.ShouldBeNull();
        menu.Options.Select(option => option.Id).ShouldBe(["gameDirectory", "video", "scale", "sound"]);
        menu.ValueOf("video").ShouldBe(new OptionValue.Text("ega"));
        menu.ValueOf("gameDirectory").ShouldBeNull();
        menu.ValueOf("scale").ShouldBe(new OptionValue.Int(2));
        File.Exists(rig.SettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Load_GivenSettingsFileValues_ShouldShowThem()
    {
        // Arrange.
        using var rig = new Rig(settings: """{ "video": "cga", "scale": 9, "sound": false }""");

        // Act.
        var menu = rig.Load();

        // Assert.
        menu.ValueOf("video").ShouldBe(new OptionValue.Text("cga"));
        menu.ValueOf("scale").ShouldBe(new OptionValue.Int(2));
        menu.ValueOf("sound").ShouldBe(new OptionValue.Bool(false));
    }

    [Fact]
    public void Load_GivenAMissingDescriptor_ShouldBeDisabledWithAReasonAndRefuseChanges()
    {
        // Arrange.
        using var rig = new Rig(descriptor: null);

        // Act.
        var menu = rig.Load();
        var result = menu.Set("video", new OptionValue.Text("cga"));

        // Assert.
        menu.DisabledReason.ShouldNotBeNull().ShouldContain("ultima1.options.json was not found");
        menu.Options.ShouldBeEmpty();
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe(menu.DisabledReason);
        File.Exists(rig.SettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Load_GivenNoDescriptorFileButAnEmbeddedCopy_ShouldUseTheEmbeddedCopy()
    {
        // Arrange.
        using var rig = new Rig(descriptor: null);

        // Act.
        var menu = OptionsMenu.Load(rig.DescriptorPath, rig.Settings, Descriptor);

        // Assert.
        menu.DisabledReason.ShouldBeNull();
        menu.Options.Select(option => option.Id).ShouldBe(["gameDirectory", "video", "scale", "sound"]);
    }

    [Fact]
    public void Load_GivenADescriptorFileAndAnEmbeddedCopy_ShouldPreferTheFileOnDisk()
    {
        // Arrange.
        const string OnDisk = """{ "schemaVersion": 1, "game": "ultima1", "options": [ { "id": "sound", "label": "Sound", "kind": "bool", "scope": "live", "default": true } ] }""";
        using var rig = new Rig(descriptor: OnDisk);

        // Act.
        var menu = OptionsMenu.Load(rig.DescriptorPath, rig.Settings, Descriptor);

        // Assert.
        menu.Options.Select(option => option.Id).ShouldBe(["sound"]);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{ "schemaVersion": 9, "game": "ultima1", "options": [] }""")]
    public void Load_GivenAnInvalidDescriptor_ShouldBeDisabledWithAReason(string descriptor)
    {
        // Arrange.
        using var rig = new Rig(descriptor);

        // Act.
        var menu = rig.Load();

        // Assert.
        menu.DisabledReason.ShouldNotBeNull().ShouldContain("is not valid");
        menu.Options.ShouldBeEmpty();
    }

    [Fact]
    public void Load_GivenTheDescriptorPathIsADirectory_ShouldBeDisabledWithAReason()
    {
        // Arrange.
        using var rig = new Rig(descriptor: null);
        Directory.CreateDirectory(rig.DescriptorPath);

        // Act.
        var menu = rig.Load();

        // Assert.
        menu.DisabledReason.ShouldNotBeNull();
    }
}
