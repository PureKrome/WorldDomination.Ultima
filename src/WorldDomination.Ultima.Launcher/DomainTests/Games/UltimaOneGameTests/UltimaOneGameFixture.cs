namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

internal static class UltimaOneGameFixture
{
    internal sealed class Rig : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public Rig(IInstallSources? sources = null, TimeSpan? timeout = null)
        {
            Exe = _temp.Combine("game.exe");
            File.WriteAllText(Exe, "stub");
            SettingsPath = _temp.Combine("data", "settings.json");
            Sources = sources ?? new FakeSources();
            LauncherSettingsPath = _temp.Combine("data", "launcher", "settings.json");
            Game = new UltimaOneGame(Exe, new SettingsFile(SettingsPath), new LauncherSettingsFile(LauncherSettingsPath), Sources, Runner, Starter, timeout);
        }

        public string Exe { get; }

        public string SettingsPath { get; }

        public string LauncherSettingsPath { get; }

        public IInstallSources Sources { get; }

        public FakeRunner Runner { get; } = new();

        public FakeStarter Starter { get; } = new();

        public UltimaOneGame Game { get; }

        public string Temp(string name) => _temp.Combine(name);

        public void Dispose() => _temp.Dispose();
    }
}
