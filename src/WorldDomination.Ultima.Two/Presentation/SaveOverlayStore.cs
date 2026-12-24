using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The map, monster, talk and <c>PLAYER</c> files the world code reads and writes, over two folders. The game folder is read only: a file the game saves back gets a changed copy in the
/// save folder, and from then on the save folder's copy is the one read. <c>PLAYER</c> lives in the save folder alone, so the shipped one is never used as a
/// character (see <see cref="SaveFolderPlayerFile"/>). Names are matched ignoring letter case. A write replaces the file whole (see <see cref="SaveFile"/>), and
/// <c>PLAYER</c> keeps the one before it as <c>PLAYER.bak</c>.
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
            // A file not saved yet is read from the game folder; its first write creates the save folder's copy, already changed.
            string? source = Locate(fileName);
            if (source is null)
            {
                return false;
            }

            byte[] previous = File.ReadAllBytes(source);
            var content = new byte[Math.Max(previous.Length, head.Length)];
            previous.CopyTo(content, 0);
            head.CopyTo(content);

            Directory.CreateDirectory(saveDirectory);
            string path = _resolver.Find(saveDirectory, fileName) ?? Path.Combine(saveDirectory, Path.GetFileName(source));
            if (IsPlayer(fileName))
            {
                SaveFile.ReplaceKeepingPrevious(_resolver, path, previous, content);
            }
            else
            {
                SaveFile.Replace(path, content);
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            return false;
        }
    }

    /// <summary>
    /// True when the save folder is the game folder or inside it, which would write into the installed game. Both are compared where they really lead (<see cref="RealPath"/>),
    /// ignoring letter case on every system, which errs towards refusing. On Windows the folders are also compared by identity, for a network path to this PC.
    /// </summary>
    /// <exception cref="IOException">A folder cannot be resolved.</exception>
    public static bool SaveIsInsideGame(string gameDirectory, string saveDirectory)
    {
        string game = RealPath.OfFolder(gameDirectory);
        string save = RealPath.OfFolder(saveDirectory);
        string inside = Path.EndsInDirectorySeparator(game) ? game : game + Path.DirectorySeparatorChar;
        return save.Equals(game, StringComparison.OrdinalIgnoreCase) || save.StartsWith(inside, StringComparison.OrdinalIgnoreCase)
            || (OperatingSystem.IsWindows() && RealPath.IsSameOrBelow(save, game));
    }

    private string? Locate(string fileName)
    {
        string? saved = _resolver.Find(saveDirectory, fileName);
        return saved ?? (IsPlayer(fileName) ? null : _resolver.Find(gameDirectory, fileName));
    }

    private static bool IsPlayer(string fileName) => string.Equals(fileName, MapFileNames.Player, StringComparison.OrdinalIgnoreCase);
}
