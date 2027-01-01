namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

public sealed class SaveSkipOptionsMenuTests
{
    [Fact]
    public void SaveSkipOptionsMenu_GivenAGame_ShouldBeReadBackPerGameAndSetTheFlow()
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
    public void SaveSkipOptionsMenu_GivenAnUnreadableFile_ShouldRefuseAndLeaveItAlone()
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
}
