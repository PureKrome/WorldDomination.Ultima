using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Interiors;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>The state of one required game data file in the game directory.</summary>
public enum GameFileState
{
    Ok,
    Missing,
    TooShort
}

/// <summary>One inspected file: its name, the smallest size the loaders accept, and what was found.</summary>
public sealed record GameFileCheck(string Name, int MinimumSize, GameFileState State, long ActualSize);

/// <summary>The result of inspecting the game data files for all three video adapters. Reusable by any host.</summary>
public sealed class GameFileReport(string gameDirectory, IReadOnlyList<GameFileCheck> files)
{
    public string GameDirectory { get; } = gameDirectory;
    public IReadOnlyList<GameFileCheck> Files { get; } = files;
    public IReadOnlyList<GameFileCheck> Problems { get; } = files.Where(file => file.State != GameFileState.Ok).ToArray();
    public bool IsOk => Problems.Count == 0;

    /// <summary>Host-only text (D3 in docs/ultima1/bugs_and_differences.md); DOS has no counterpart.</summary>
    public string ToMessage()
    {
        if (IsOk)
        {
            return "All game files were found.";
        }

        var lines = Problems.Select(file => file.State == GameFileState.Missing
            ? $"{file.Name}: missing"
            : $"{file.Name}: too short ({file.ActualSize} bytes, needs at least {file.MinimumSize})");
        return "Some game files are missing or too short.\n\n"
            + string.Join('\n', lines)
            + $"\n\nGame folder: {GameDirectory}\n\n"
            + "Copy these files from your Ultima I install into that folder, or start the game with --game-dir <path> pointing at your Ultima I install.";
    }
}

/// <summary>
/// Startup check of every game data file (the .BIN files and the castle picture) the loaders read for CGA, EGA and Tandy. A file is too short when it is
/// under the largest minimum any loader needs; extra trailing bytes are accepted. Files are only measured.
/// </summary>
public static class GameFileInspection
{
    private static readonly VideoAdapter[] Adapters = [VideoAdapter.Cga, VideoAdapter.Ega, VideoAdapter.Tandy];

    /// <summary>Lists each required file with the minimum size the loaders need (the largest across loaders).</summary>
    public static IReadOnlyList<(string Name, int MinimumSize)> RequiredFiles()
    {
        var sizes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        void Need(string name, int size) => sizes[name] = Math.Max(sizes.GetValueOrDefault(name), size);

        Need(OutMap.FileName, OutMap.FileSize);
        Need(InteriorVisit.LayoutFileName, InteriorVisit.LayoutFileSize);
        Need("NIF.BIN", MondainArena.EndingSize);
        foreach (var adapter in Adapters)
        {
            Need(LauncherAssets.CastleFileName(adapter), LauncherAssets.CastleFileSize(adapter));
            Need(OutTileSet.FileName(adapter), OutTileSet.FileSize(adapter));
            Need(TownTileSet.FileName(adapter), TownTileSet.FileSize(adapter));
            var names = MondainTiles.FileNames(adapter);
            var mondain = MondainTiles.MinimumSizes(adapter);
            Need(names.Mondain, mondain.Mondain);
            Need(names.Tiles, mondain.Tiles);
            string prefix = names.Mondain[..3];
            Need($"{prefix}SPACE.BIN", SpaceAssets.FlightBankSize);
            Need($"{prefix}FIGHT.BIN", SpaceAssets.FightBankSize);
        }

        return sizes.Select(pair => (pair.Key, pair.Value)).ToArray();
    }

    /// <exception cref="AmbiguousGameFileException">Two files differ from a required name only by letter case.</exception>
    public static GameFileReport Inspect(string gameDirectory, IGameFileResolver? resolver = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameDirectory);
        resolver ??= GameFileResolver.Default;
        var files = RequiredFiles()
            .Select(file => Check(gameDirectory, file.Name, file.MinimumSize, resolver))
            .ToArray();
        return new GameFileReport(gameDirectory, files);
    }

    private static GameFileCheck Check(string directory, string name, int minimum, IGameFileResolver resolver)
    {
        long? length = Measure(directory, name, resolver);
        var state = length is null ? GameFileState.Missing
            : length < minimum ? GameFileState.TooShort
            : GameFileState.Ok;
        return new GameFileCheck(name, minimum, state, length ?? 0);
    }

    private static long? Measure(string directory, string name, IGameFileResolver resolver)
    {
        string? path = resolver.Find(directory, name);
        return path is null ? null : new FileInfo(path).Length;
    }
}
