namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

internal static class SkipOptionsMenuFixture
{
    internal static UltimaOneGame NewGame(TempDirectory temp) =>
        new(
            temp.Combine("game.exe"),
            new SettingsFile(temp.Combine("data", "settings.json")),
            new LauncherSettingsFile(temp.Combine("launcher", "settings.json")),
            new FakeSources(),
            new FakeRunner(),
            new FakeStarter());
}
