namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameCheckTests;

internal static class GameCheckFixture
{
    internal static GameCheckResult Run(string? commandLine, IGameFileResolver? resolver = null) =>
        GameCheck.Run(
            new GameSettingsService(new NoSettings(), "settings.json"),
            commandLine,
            () => Path.GetFullPath("u2-default"),
            "saves",
            "settings.json",
            resolver);

    internal sealed class NoSettings : ISettingsStore
    {
        public string? Read(string path) => null;
    }
}
