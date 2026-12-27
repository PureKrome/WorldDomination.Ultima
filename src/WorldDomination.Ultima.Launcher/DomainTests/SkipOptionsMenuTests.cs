using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class SkipOptionsMenuTests
{
    [Fact]
    public void SkipOptionsMenu_RoundTripsAndKeepsUnknownKeys()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("launcher", "settings.json");
        Directory.CreateDirectory(temp.Combine("launcher"));
        File.WriteAllText(path, """{ "theme": "dark", "games": { "ultima1": { "executablePath": "x", "extra": 7 }, "ultima4": { "a": 1 } } }""");
        var file = new LauncherSettingsFile(path);

        // Act.
        var saved = file.Save(file.Read().WithSkipOptionsMenu("ultima1", skip: true));
        var read = file.Read();
        string text = File.ReadAllText(path);

        // Assert.
        saved.ShouldBeOfType<SaveResult.Saved>();
        read.SkipOptionsMenuOf("ultima1").ShouldBeTrue();
        read.SkipOptionsMenuOf("ultima4").ShouldBeFalse();
        read.ExecutablePathOf("ultima1").ShouldBe("x");
        text.ShouldContain("\"skipOptionsMenu\": true");
        text.ShouldContain("\"theme\"");
        text.ShouldContain("\"extra\"");
        text.ShouldContain("\"ultima4\"");
    }

    [Fact]
    public void SkipOptionsMenu_TurnedOff_RemovesTheKey()
    {
        // Arrange.
        var on = new LauncherSettings().WithSkipOptionsMenu("ultima1", skip: true);

        // Act.
        var off = on.WithSkipOptionsMenu("ultima1", skip: false);

        // Assert.
        off.SkipOptionsMenuOf("ultima1").ShouldBeFalse();
        off.ToJson().ShouldNotContain("skipOptionsMenu");
        new LauncherSettings().SkipOptionsMenuOf("ultima1").ShouldBeFalse();
    }

    [Fact]
    public void Game_SaveSkipOptionsMenu_IsReadBackAndSetsTheFlow()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var game = NewGame(temp);

        // Act.
        bool before = game.SkipOptionsMenu;
        var saved = game.SaveSkipOptionsMenu(skip: true);
        var flow = new LauncherFlow(_ => game.SkipOptionsMenu);

        // Assert.
        before.ShouldBeFalse();
        saved.ShouldBeOfType<SaveResult.Saved>();
        game.SkipOptionsMenu.ShouldBeTrue();
        flow.Choose("ultima1").ShouldBe(FlowStep.Starting);
    }

    [Fact]
    public void Game_SaveSkipOptionsMenu_UnreadableFile_IsRefusedAndLeftAlone()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var game = NewGame(temp);
        string path = temp.Combine("launcher", "settings.json");
        Directory.CreateDirectory(temp.Combine("launcher"));
        File.WriteAllText(path, "{ not json");

        // Act.
        var result = game.SaveSkipOptionsMenu(skip: true);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(path).ShouldBe("{ not json");
    }

    [Fact]
    public void UltimaTwoGame_SaveSkipOptionsMenu_IsReadBackPerGameAndSetsTheFlow()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var launcher = new LauncherSettingsFile(temp.Combine("launcher", "settings.json"));
        var two = new UltimaTwoGame(temp.Combine("two.exe"), new SettingsFile(temp.Combine("data", "settings.json")), launcher, new FakeSources(), new FakeRunner(), new FakeStarter());

        // Act.
        bool before = two.SkipOptionsMenu;
        var saved = two.SaveSkipOptionsMenu(skip: true);
        var flow = new LauncherFlow(_ => two.SkipOptionsMenu);

        // Assert.
        before.ShouldBeFalse();
        saved.ShouldBeOfType<SaveResult.Saved>();
        two.SkipOptionsMenu.ShouldBeTrue();
        launcher.Read().SkipOptionsMenuOf(GameCatalog.UltimaTwoId).ShouldBeTrue();
        launcher.Read().SkipOptionsMenuOf(GameCatalog.UltimaOneId).ShouldBeFalse();
        flow.Choose(GameCatalog.UltimaTwoId).ShouldBe(FlowStep.Starting);
    }

    [Fact]
    public void UltimaTwoGame_SaveSkipOptionsMenu_UnreadableFile_IsRefusedAndLeftAlone()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("launcher", "settings.json");
        Directory.CreateDirectory(temp.Combine("launcher"));
        File.WriteAllText(path, "{ not json");
        var two = new UltimaTwoGame(temp.Combine("two.exe"), new SettingsFile(temp.Combine("data", "settings.json")), new LauncherSettingsFile(path), new FakeSources(), new FakeRunner(), new FakeStarter());

        // Act.
        var result = two.SaveSkipOptionsMenu(skip: true);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(path).ShouldBe("{ not json");
    }

    [Fact]
    public void Game_LoadOptionsMenu_ReadsTheDescriptorBesideThePortProgram()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var game = NewGame(temp);

        // Act and assert: no descriptor beside the exe, then the shipped shape.
        game.LoadOptionsMenu().DisabledReason.ShouldNotBeNull();
        File.WriteAllText(
            temp.Combine("ultima1.options.json"),
            """{ "schemaVersion": 1, "game": "ultima1", "options": [ { "id": "gameDirectory", "label": "Game directory", "kind": "folder", "scope": "launcherOnly", "default": null } ] }""");
        var menu = game.LoadOptionsMenu();
        menu.DisabledReason.ShouldBeNull();
        menu.Options.Count.ShouldBe(1);
    }

    [Fact]
    public void SettingsFile_SaveGameDirectory_KeepsUnknownKeysAndRemovesTheValueWhenCleared()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, """{ "video": "cga", "future": true }""");
        var file = new SettingsFile(path);

        // Act.
        file.SaveGameDirectory(temp.Combine("g")).ShouldBeOfType<SaveResult.Saved>();
        string withFolder = File.ReadAllText(path);
        file.SaveGameDirectory(null).ShouldBeOfType<SaveResult.Saved>();
        string cleared = File.ReadAllText(path);

        // Assert.
        withFolder.ShouldContain("gameDirectory");
        withFolder.ShouldContain("\"future\": true");
        withFolder.ShouldContain("\"video\": \"cga\"");
        cleared.ShouldNotContain("gameDirectory");
        cleared.ShouldContain("\"future\": true");
    }

    [Fact]
    public void SettingsFile_SaveGameDirectory_UnreadableFile_IsNotOverwritten()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string path = temp.Combine("settings.json");
        File.WriteAllText(path, "{ not json");

        // Act.
        var result = new SettingsFile(path).SaveGameDirectory(temp.Combine("g"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(path).ShouldBe("{ not json");
    }

    [Fact]
    public void SettingsFile_ReadText_MissingNoPathAndDirectory_ReturnNull()
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(temp.Combine("dir"));

        // Act and assert.
        new SettingsFile(null).ReadText().ShouldBeNull();
        new SettingsFile(temp.Combine("none.json")).ReadText().ShouldBeNull();
        new SettingsFile(temp.Combine("dir")).ReadText().ShouldBeNull();
    }

    private static UltimaOneGame NewGame(TempDirectory temp) =>
        new(
            temp.Combine("game.exe"),
            new SettingsFile(temp.Combine("data", "settings.json")),
            new LauncherSettingsFile(temp.Combine("launcher", "settings.json")),
            new FakeSources(),
            new FakeRunner(),
            new FakeStarter());
}
