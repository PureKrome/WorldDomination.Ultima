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

    /// <summary>Reads only the supported executable and selected video assets through the caller's asset reader.</summary>
    public static MondainAssets Load(VideoAdapter adapter, Func<string, int, byte[]> readFile)
    {
        ArgumentNullException.ThrowIfNull(readFile);
        const string executable = "MONDAIN.EXE", endingFile = "NIF.BIN";
        byte[] file = readFile(executable, MondainArena.ReadLength);
        if (file.Length < MondainArena.ReadLength)
        {
            throw new InvalidDataException($"{executable}: truncated arena tables.");
        }

        var arena = MondainArena.Read(file)
            ?? throw new InvalidDataException($"{executable}: unsupported arena layout.");
        var names = MondainTiles.FileNames(adapter);
        var sizes = MondainTiles.FileSizes(adapter);
        byte[] mondain = readFile(names.Mondain, sizes.Mondain);
        byte[] tileFile = readFile(names.Tiles, sizes.Tiles);
        var tiles = MondainTiles.Read(
            adapter,
            mondain,
            tileFile) ?? throw new InvalidDataException($"{names.Mondain} / {names.Tiles}: truncated tile bank.");
        var ending = arena.DecodeEnding(readFile(endingFile, MondainArena.EndingSize))
            ?? throw new InvalidDataException($"{endingFile}: truncated ending image.");
        return new(arena, tiles, ending);
    }
}
