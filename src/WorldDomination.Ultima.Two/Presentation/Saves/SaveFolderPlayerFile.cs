using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.Presentation.Saves;

/// <summary>
/// The <c>PLAYER</c> file of the title menu, kept in the save folder and never in the game folder. A save folder with no <c>PLAYER</c> file is answered with a blank record, so
/// <c>C</c> can create a character there (host policy, PR #207: the original's own blank disk is what the shipped file is). A file shorter than a record is padded with zeros
/// (bugs and differences, row 13). Only a file that cannot be opened is a failure (<c>WRONG DISK</c>).
/// A write replaces the file whole and keeps the one before it as <c>PLAYER.bak</c> (see <see cref="SaveFile"/>).
/// </summary>
/// <param name="saveDirectory">The save folder; created on the first write.</param>
/// <param name="resolver">Finds the file ignoring letter case; null for the real file system.</param>
public sealed class SaveFolderPlayerFile(string saveDirectory, IGameFileResolver? resolver = null) : IPlayerFile
{
    private const byte TailMarker = 0x1a;
    private readonly IGameFileResolver _resolver = resolver ?? GameFileResolver.Default;

    /// <inheritdoc/>
    public PlayerRecord? Read()
    {
        try
        {
            string? path = _resolver.Find(saveDirectory, MapFileNames.Player);
            if (path is null)
            {
                return PlayerRecord.Empty;
            }

            var padded = new byte[PlayerRecord.RecordSize];
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                stream.ReadAtLeast(padded, padded.Length, throwOnEndOfStream: false);
            }

            PlayerRecord.TryRead(padded, out var record);
            return record;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public void Write(PlayerRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        string path = _resolver.Find(saveDirectory, MapFileNames.Player) ?? Path.Combine(saveDirectory, MapFileNames.Player);
        Directory.CreateDirectory(saveDirectory);
        if (!File.Exists(path))
        {
            SaveFile.Replace(path, record.WriteInto(NewFileTail()));
            return;
        }

        byte[] existing = File.ReadAllBytes(path);
        SaveFile.ReplaceKeepingPrevious(_resolver, path, existing, record.WriteInto(existing));
    }

    // The shipped file is 0x180 bytes: the record, then 0x1a and zeros that the game never reads (docs/ultima2/formats.md). A new file gets the same shape.
    private static byte[] NewFileTail()
    {
        var file = new byte[PlayerRecord.FileSize];
        file[PlayerRecord.RecordSize] = TailMarker;
        return file;
    }
}
