namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

public sealed class LocateExecutableTests
{
    [Theory]
    [InlineData(true, "WorldDomination.Ultima.One.Application.exe")]
    [InlineData(false, "WorldDomination.Ultima.One.Application")]
    public void LocateExecutable_GivenTheLauncherFolder_ShouldUseTheGameExeName(bool windows, string expected)
    {
        // Arrange and act.
        string path = UltimaOneGame.LocateExecutable("dir", windows);

        // Assert.
        path.ShouldBe(Path.Combine("dir", expected));
    }
}
