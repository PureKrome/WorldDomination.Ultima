using System.Collections.Immutable;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFileInspectionTests;

public abstract class GameFileInspectionTestsBase : IDisposable
{
    internal static readonly ImmutableArray<string> Shared = ["MAP.BIN", "TCD.BIN", "NIF.BIN"];

    protected readonly string _directory = Directory.CreateTempSubdirectory("game-files-").FullName;

    internal static readonly ImmutableArray<string> Castles = ["CASTLE.4", "CASTLE.16"];

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    internal static string[] AdapterFiles(string prefix) =>
        [$"{prefix}TILES.BIN", $"{prefix}TOWN.BIN", $"{prefix}MOND.BIN", $"{prefix}SPACE.BIN", $"{prefix}FIGHT.BIN"];

    protected void WriteAll(int extra = 0)
    {
        foreach (var (name, size) in GameFileInspection.RequiredFiles())
        {
            File.WriteAllBytes(Path.Combine(_directory, name), new byte[size + extra]);
        }
    }
}
