using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>The validated read-only assets needed to enter and finish MONDAIN.</summary>
public sealed class MondainAssets
{
    private readonly byte[] _ending;

    private MondainAssets(
        MondainArena arena,
        MondainTiles tiles,
        byte[] ending)
    {
        Arena = arena;
        Tiles = tiles;
        _ending = ending;
    }

    public MondainArena Arena { get; }
    public MondainTiles Tiles { get; }
    public ReadOnlySpan<byte> Ending => _ending;

    /// <summary>Reads only the selected video assets and the ending image through the caller's asset reader.</summary>
    public static MondainAssets Load(VideoAdapter adapter, Func<string, int, byte[]> readFile)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        const string endingFile = "NIF.BIN";
        var arena = MondainArena.Original();
        var names = MondainTiles.FileNames(adapter);
        var sizes = MondainTiles.FileSizes(adapter);
        byte[] mondain = readFile(names.Mondain, sizes.Mondain);
        byte[] tileFile = readFile(names.Tiles, sizes.Tiles);
        var tiles = MondainTiles.Read(
            adapter,
            mondain,
            tileFile) ?? throw new InvalidDataException($"{names.Mondain} / {names.Tiles}: truncated tile bank.");
        var ending = MondainArena.DecodeEnding(readFile(endingFile, MondainArena.EndingSize))
            ?? throw new InvalidDataException($"{endingFile}: truncated ending image.");
        return new(arena, tiles, ending);
    }
}
