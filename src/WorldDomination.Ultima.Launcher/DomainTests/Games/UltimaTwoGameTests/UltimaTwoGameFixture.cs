namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

internal static class UltimaTwoGameFixture
{
    internal static string SteamWithUltimaTwo(TempDirectory temp)
    {
        string game = Path.Combine(temp.Path, "steam", "steamapps", "common", "Ultima II");
        Directory.CreateDirectory(game);
        File.WriteAllText(
            Path.Combine(temp.Path, "steam", "steamapps", "appmanifest_3067490.acf"),
            "\"AppState\"\n{\n\t\"appid\"\t\"3067490\"\n\t\"installdir\"\t\"Ultima II\"\n}\n");
        return game;
    }

    internal sealed class Rig : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public Rig(bool exeExists = true, IInstallSources? sources = null)
        {
            Exe = _temp.Combine("two.exe");
            if (exeExists)
            {
                File.WriteAllText(Exe, "stub");
            }

            LauncherSettings = new LauncherSettingsFile(_temp.Combine("launcher", "settings.json"));
            Game = new UltimaTwoGame(Exe, new SettingsFile(SettingsPath), LauncherSettings, sources ?? new FakeSources(), Runner, Starter, TimeSpan.FromMilliseconds(100));
        }

        public string Exe { get; }

        public LauncherSettingsFile LauncherSettings { get; }

        public string LauncherSettingsPath => _temp.Combine("launcher", "settings.json");

        public string SettingsPath => _temp.Combine("two", "settings.json");

        public FakeRunner Runner { get; } = new();

        public FakeStarter Starter { get; } = new();

        public UltimaTwoGame Game { get; }

        public string Temp(string name) => _temp.Combine(name);

        public void Dispose() => _temp.Dispose();
    }
}
