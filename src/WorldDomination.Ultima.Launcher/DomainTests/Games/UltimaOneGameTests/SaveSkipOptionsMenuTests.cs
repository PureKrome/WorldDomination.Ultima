using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests.SkipOptionsMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

public sealed class SaveSkipOptionsMenuTests
{
    [Fact]
    public void SaveSkipOptionsMenu_GivenAGame_ShouldBeReadBackAndSetTheFlow()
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
    public void SaveSkipOptionsMenu_GivenAnUnreadableFile_ShouldRefuseAndLeaveItAlone()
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
}
