using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The map, monster, talk and <c>PLAYER</c> files the world code reads and writes, over two folders. The game folder is read only: a file the game saves back is first copied into the
/// save folder and then changed there, and from then on the save folder's copy is the one read. <c>PLAYER</c> lives in the save folder alone, so the shipped one is never used as a
/// character (see <see cref="SaveFolderPlayerFile"/>). Names are matched ignoring letter case.
/// </summary>
/// <param name="gameDirectory">The Ultima II folder (never written).</param>
/// <param name="saveDirectory">The folder for changed files.</param>
/// <param name="resolver">Finds files ignoring letter case; null for the real file system.</param>
public sealed class SaveOverlayStore(string gameDirectory, string saveDirectory, IGameFileResolver? resolver = null) : IGameFileStore
{
    private readonly IGameFileResolver _resolver = resolver ?? GameFileResolver.Default;

    /// <inheritdoc/>
    public byte[]? ReadHead(string fileName, int length)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        try
        {
            string? path = Locate(fileName);
            if (path is null)
            {
                return null;
            }

            var head = new byte[length];
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return stream.ReadAtLeast(head, length, throwOnEndOfStream: false) == length ? head : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public bool WriteHead(string fileName, ReadOnlySpan<byte> head)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        try
        {
            string? path = _resolver.Find(saveDirectory, fileName) ?? CopyFromGameFolder(fileName);
            if (path is null)
            {
                return false;
            }

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.Read);
            stream.Write(head);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            return false;
        }
    }

    /// <summary>True when the save folder is the game folder or inside it, which would write into the installed game.</summary>
    public static bool SaveIsInsideGame(string gameDirectory, string saveDirectory)
    {
        string game = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameDirectory));
        string save = Path.TrimEndingDirectorySeparator(Path.GetFullPath(saveDirectory));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return save.Equals(game, comparison) || save.StartsWith(game + Path.DirectorySeparatorChar, comparison);
    }

    private string? Locate(string fileName)
    {
        string? saved = _resolver.Find(saveDirectory, fileName);
        return saved ?? (IsPlayer(fileName) ? null : _resolver.Find(gameDirectory, fileName));
    }

    // The first write of a file copies it whole from the game folder. PLAYER is never copied: the character form creates it in the save folder.
    private string? CopyFromGameFolder(string fileName)
    {
        if (IsPlayer(fileName))
        {
            return null;
        }

        string? original = _resolver.Find(gameDirectory, fileName);
        if (original is null)
        {
            return null;
        }

        Directory.CreateDirectory(saveDirectory);
        string copy = Path.Combine(saveDirectory, Path.GetFileName(original));
        File.Copy(original, copy, overwrite: false);
        File.SetAttributes(copy, FileAttributes.Normal); // A read-only game file would otherwise make the copy unwritable.
        return copy;
    }

    private static bool IsPlayer(string fileName) => string.Equals(fileName, MapFileNames.Player, StringComparison.OrdinalIgnoreCase);
}
