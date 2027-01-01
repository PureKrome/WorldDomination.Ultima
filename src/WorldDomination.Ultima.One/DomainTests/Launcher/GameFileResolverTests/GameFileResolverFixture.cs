namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFileResolverTests;

internal static class GameFileResolverFixture
{
    internal static readonly string Folder = Path.Combine(Path.GetTempPath(), "fake-game");

    internal static GameFileResolver Over(params string[] names) =>
        new(directory => directory == Folder ? names.Select(name => Path.Combine(directory, name)) : []);
}
