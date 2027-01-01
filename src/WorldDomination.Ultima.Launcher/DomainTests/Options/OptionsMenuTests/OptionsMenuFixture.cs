using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.DomainTests.Options.OptionsMenuTests;

internal static class OptionsMenuFixture
{
    internal const string Descriptor = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "gameDirectory", "label": "Game directory", "kind": "folder", "scope": "launcherOnly", "default": null },
            { "id": "video", "label": "Video adapter", "kind": "choice", "scope": "liveWithReload", "default": "ega",
              "choices": [ { "value": "cga", "label": "CGA" }, { "value": "ega", "label": "EGA" }, { "value": "tandy", "label": "Tandy" } ] },
            { "id": "scale", "label": "Scale", "kind": "int", "scope": "live", "default": 2, "min": 1, "max": 4 },
            { "id": "sound", "label": "Sound", "kind": "bool", "scope": "live", "default": true }
          ]
        }
        """;

    internal sealed class Rig : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public Rig(string? descriptor = Descriptor, string? settings = null)
        {
            DescriptorPath = _temp.Combine("exe", OptionsDescriptor.UltimaOneFileName);
            SettingsPath = _temp.Combine("data", "settings.json");
            if (descriptor is not null)
            {
                Directory.CreateDirectory(_temp.Combine("exe"));
                System.IO.File.WriteAllText(DescriptorPath, descriptor);
            }

            if (settings is not null)
            {
                Directory.CreateDirectory(_temp.Combine("data"));
                System.IO.File.WriteAllText(SettingsPath, settings);
            }

            Settings = new SettingsFile(SettingsPath);
        }

        public string DescriptorPath { get; }

        public string SettingsPath { get; }

        public SettingsFile Settings { get; }

        public OptionsMenu Load() => OptionsMenu.Load(DescriptorPath, Settings);

        public string Text() => System.IO.File.ReadAllText(SettingsPath);

        public string Temp(string name) => _temp.Combine(name);

        public void Dispose() => _temp.Dispose();
    }
}
