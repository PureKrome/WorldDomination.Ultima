using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.Application;

/// <summary>
/// Appends audio failures to <c>audio.log</c> in the settings folder (never the game folder). Without a settings folder, when the file cannot be written for any reason, or once it is larger than
/// <see cref="MaximumBytes"/>, nothing is written: a diagnosis aid must never stop the game or fill the disk.
/// </summary>
internal sealed class FileAudioLog(string? path) : IAudioLog
{
    /// <summary>The size after which nothing more is appended.</summary>
    public const long MaximumBytes = 64 * 1024;

    public void Write(string line)
    {
        if (path is null)
        {
            return;
        }

        try
        {
            if (File.Exists(path) && new FileInfo(path).Length > MaximumBytes)
            {
                return;
            }

            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, line + Environment.NewLine);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // The log is a diagnosis aid; whatever is wrong with the path, the game goes on without it.
        }
    }
}
