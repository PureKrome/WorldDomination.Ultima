using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests.UltimaTwoGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

public sealed class ResolvePortTests
{
    [Fact]
    public void ResolvePort_GivenAPathChosenInTheLauncherSettings_ShouldUseIt()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = Path.GetFullPath(rig.Temp("elsewhere.exe"));
        rig.LauncherSettings.Save(rig.LauncherSettings.Read().WithExecutablePath(GameCatalog.UltimaTwoId, chosen));

        // Act.
        var port = rig.Game.ResolvePort();

        // Assert.
        port.Path.ShouldBe(chosen);
        port.Source.ShouldBe(PortSource.Chosen);
    }
}
