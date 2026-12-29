namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// Startup check of the Ultima II data files whose names and read sizes are recorded in docs/ultima2/exe/ULTIMAII.EXE.md ("Files: DOS FCB calls"):
/// the six <c>PIC*</c> pictures (0x4000 bytes each, read into video RAM), <c>PLAYER</c> (0x100) and <c>MONSTERS</c> (0x800). A file is too short
/// when it is under the byte count the game reads; extra trailing bytes are accepted (the shipped files carry a 128-byte tail). Files are only measured.
/// </summary>
/// <remarks>
/// Blocker (U2-A evidence): the <c>MAPX##</c>, <c>MAPG##</c>, <c>MONX##</c>, <c>MONG##</c>, <c>TLKX##</c> and <c>TLKG##</c> families are built from digits
/// at run time, and the docs give the pattern but not the set of existing names, so they are not checked until that list is recorded.
/// </remarks>
public static class GameFileInspection
{
    /// <summary>Bytes read from each <c>PIC*</c> file (<c>CX</c> at the read; docs/ultima2/exe/ULTIMAII.EXE.md).</summary>
    public const int PictureReadSize = 0x4000;

    /// <summary>Bytes read from <c>PLAYER</c> (<c>CX=0x100</c>; the file on disk is 0x180).</summary>
    public const int PlayerReadSize = 0x100;

    /// <summary>Bytes read from <c>MONSTERS</c> (<c>CX=0x800</c>).</summary>
    public const int MonstersReadSize = 0x800;

    private static readonly string[] PictureNames = ["PICDRA", "PICOUT", "PICTWN", "PICDNG", "PICSPA", "PICMIN"];

    /// <summary>Lists each required file with the smallest size the game reads, for one adapter.</summary>
    public static IReadOnlyList<(string Name, int MinimumSize)> RequiredFiles(DisplayAdapter adapter) => adapter switch
    {
        // The picture files are CGA bitmaps read straight into B800:0; no other adapter's files were seen.
        DisplayAdapter.Cga =>
        [
            .. PictureNames.Select(name => (name, PictureReadSize)),
            ("PLAYER", PlayerReadSize),
            ("MONSTERS", MonstersReadSize)
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    /// <summary>Lists each required file across every supported adapter (the largest minimum wins).</summary>
    public static IReadOnlyList<(string Name, int MinimumSize)> RequiredFiles()
    {
        var sizes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var adapter in DisplayAdapters.Supported)
        {
            foreach (var (name, size) in RequiredFiles(adapter))
            {
                sizes[name] = Math.Max(sizes.GetValueOrDefault(name), size);
            }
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
        string? path = resolver.Find(directory, name);
        long? length = path is null ? null : new FileInfo(path).Length;
        var state = length is null ? GameFileState.Missing
            : length < minimum ? GameFileState.TooShort
            : GameFileState.Ok;
        return new GameFileCheck(name, minimum, state, length ?? 0);
    }
}
