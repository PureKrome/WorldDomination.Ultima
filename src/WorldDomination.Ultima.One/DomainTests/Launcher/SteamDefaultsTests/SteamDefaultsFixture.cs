namespace WorldDomination.Ultima.One.DomainTests.Launcher.SteamDefaultsTests;

internal static class SteamDefaultsFixture
{
    internal static string Game(params string[] parts) => Path.Combine([.. parts, "steamapps", "common", "Ultima I"]);
}
