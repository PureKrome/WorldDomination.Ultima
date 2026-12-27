using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class OptionsMenuTests
{
    private const string Descriptor = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "gameDirectory", "label": "Game directory", "kind": "folder", "scope": "launcherOnly", "default": null },
            { "id": "video", "label": "Video adapter", "kind": "choice", "scope": "liveWithReload", "default": "ega",
              "choices": [ { "value": "cga", "label": "CGA" }, { "value": "ega", "label": "EGA" }, { "value": "tandy", "label": "Tandy" } ] },
            { "id": "scale", "label": "Scale", "kind": "int", "scope": "live", "default": 2, "min": 1, "max": 4 },
            { "id": "sound", "label": "Sound", "kind": "bool", "scope": "live", "default": true }
          ]
        }
        """;

    private sealed class Rig : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public Rig(string? descriptor = Descriptor, string? settings = null)
        {
            DescriptorPath = _temp.Combine("exe", OptionsDescriptor.UltimaOneFileName);
            SettingsPath = _temp.Combine("data", "settings.json");
            if (descriptor is not null)
            {
                Directory.CreateDirectory(_temp.Combine("exe"));
                System.IO.File.WriteAllText(DescriptorPath, descriptor);
            }

            if (settings is not null)
            {
                Directory.CreateDirectory(_temp.Combine("data"));
                System.IO.File.WriteAllText(SettingsPath, settings);
            }

            Settings = new SettingsFile(SettingsPath);
        }

        public string DescriptorPath { get; }

        public string SettingsPath { get; }

        public SettingsFile Settings { get; }

        public OptionsMenu Load() => OptionsMenu.Load(DescriptorPath, Settings);

        public string Text() => System.IO.File.ReadAllText(SettingsPath);

        public string Temp(string name) => _temp.Combine(name);

        public void Dispose() => _temp.Dispose();
    }

    [Fact]
    public void Load_NoSettingsFile_ShowsTheDescriptorDefaults()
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
    public void Load_SettingsFileValues_ShowThem()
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
    public void Set_EachChange_IsWrittenAtOnceAndKeepsUnknownKeys()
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
    public void Set_TheDefault_WritesNoValueAndRemovesAnEarlierOne()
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
    public void Set_TheDefaultWithNoFile_WritesNoVideoValue()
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
    public void Set_FolderThenNull_StoresThePathThenRemovesIt()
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
    public void Set_IllegalValueOrUnknownOption_FailsAndChangesNothing()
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
    public void Set_UnreadableSettingsFile_FailsAndLeavesItAlone()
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
    public void Load_MissingDescriptor_IsDisabledWithAReasonAndRefusesChanges()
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
    public void Load_NoDescriptorFileButEmbeddedCopy_UsesTheEmbeddedCopy()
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
    public void Load_DescriptorFileAndEmbeddedCopy_TheFileOnDiskWins()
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
    public void Load_InvalidDescriptor_IsDisabledWithAReason(string descriptor)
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
    public void Load_DescriptorPathIsADirectory_IsDisabledWithAReason()
    {
        // Arrange.
        using var rig = new Rig(descriptor: null);
        Directory.CreateDirectory(rig.DescriptorPath);

        // Act.
        var menu = rig.Load();

        // Assert.
        menu.DisabledReason.ShouldNotBeNull();
    }

    [Fact]
    public void DescriptorPathFor_PortProgram_IsBesideIt()
    {
        // Arrange.
        string exe = Path.Combine(Path.GetTempPath(), "bin", "game.exe");

        // Act.
        string path = OptionsMenu.DescriptorPathFor(exe);

        // Assert.
        path.ShouldBe(Path.Combine(Path.GetTempPath(), "bin", "ultima1.options.json"));
    }

    [Fact]
    public async Task Set_ManyQuickChanges_AreAllKept()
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
    public void BuiltInGameDirectoryDescriptor_MatchesTheShippedDescriptor()
    {
        // Arrange.
        string? directory = AppContext.BaseDirectory;
        string? shipped = null;
        while (directory is not null && shipped is null)
        {
            string candidate = Path.Combine(directory, "src", "WorldDomination.Ultima.One", "Application", OptionsDescriptor.UltimaOneFileName);
            shipped = File.Exists(candidate) ? candidate : null;
            directory = Path.GetDirectoryName(directory);
        }

        // Act.
        var parsed = OptionsDescriptor.Parse(File.ReadAllText(shipped!)).ShouldBeOfType<DescriptorResult.Valid>().Descriptor;
        var shippedOption = parsed.Find("gameDirectory").ShouldNotBeNull();
        var builtIn = SettingsFile.GameDirectoryDescriptor.Find("gameDirectory").ShouldNotBeNull();

        // Assert.
        builtIn.Kind.ShouldBe(shippedOption.Kind);
        builtIn.Scope.ShouldBe(shippedOption.Scope);
        builtIn.Default.ShouldBe(shippedOption.Default);
        builtIn.Label.ShouldBe(shippedOption.Label);
    }}
