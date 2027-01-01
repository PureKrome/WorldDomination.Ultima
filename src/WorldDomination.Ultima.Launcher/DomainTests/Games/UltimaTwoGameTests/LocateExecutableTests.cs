namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

public sealed class LocateExecutableTests
{
    [Fact]
    public void LocateExecutable_GivenTheLauncherFolder_ShouldUseTheTwoApplicationName()
    {
        // Act and assert.
        UltimaTwoGame.LocateExecutable("dir", windows: true).ShouldEndWith("WorldDomination.Ultima.Two.Application.exe");
        UltimaTwoGame.LocateExecutable("dir", windows: false).ShouldEndWith("WorldDomination.Ultima.Two.Application");
    }
}
