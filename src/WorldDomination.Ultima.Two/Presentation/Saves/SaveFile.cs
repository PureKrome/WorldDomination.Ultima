using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.Presentation.Saves;

/// <summary>
/// How a file in the save folder is written (host policy, decision U2-G11): the whole new content goes to a new temporary file beside the target, which then takes the target's name.
/// A crash or a failed write leaves the old file or the new one, never a half-written one, and a link standing at the target is replaced rather than written through.
/// </summary>
internal static class SaveFile
{
    private const string BackupSuffix = ".bak";

    public static void Replace(string path, ReadOnlySpan<byte> content)
    {
        // A name nobody else has, opened with CreateNew: nothing already in the folder is ever written through.
        string staged = Path.Combine(Path.GetDirectoryName(path)!, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            File.Move(staged, path, overwrite: true);
        }
        finally
        {
            Discard(staged);
        }
    }

    /// <summary>
    /// <see cref="Replace"/>, after keeping <paramref name="previous"/>, the content now at <paramref name="path"/>, as the one previous version in <c>&lt;name&gt;.bak</c>.
    /// When the backup cannot be written the file is left as it was.
    /// </summary>
    public static void ReplaceKeepingPrevious(IGameFileResolver resolver, string path, ReadOnlySpan<byte> previous, ReadOnlySpan<byte> content)
    {
        string folder = Path.GetDirectoryName(path)!;
        string backupName = Path.GetFileName(path) + BackupSuffix;
        Replace(resolver.Find(folder, backupName) ?? Path.Combine(folder, backupName), previous);
        Replace(path, content);
    }

    private static void Discard(string staged)
    {
        try
        {
            File.Delete(staged); // Nothing to do after a successful move.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A cleanup error must not hide the failure that led here.
        }
    }
}
