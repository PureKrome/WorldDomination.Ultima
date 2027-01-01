namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

internal static class GameSettingsFixture
{
    internal static readonly string Full = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "u2-game"));

    internal static GameSettingsService Service(string? text, string? path = "settings.json", Exception? failure = null) =>
        new(new FakeStore(text, failure), path);

    internal sealed class FakeStore(string? text, Exception? failure = null) : ISettingsStore
    {
        public string? Read(string path) => failure is null ? text : throw failure;
    }
}
