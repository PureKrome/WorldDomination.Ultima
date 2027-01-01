using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests.SkipOptionsMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

public sealed class LoadOptionsMenuTests
{
    [Fact]
    public void LoadOptionsMenu_GivenADescriptorBesideThePortProgram_ShouldReadIt()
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
}
