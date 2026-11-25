using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>The result of saving the game's settings.</summary>
public abstract record SaveResult
{
    private SaveResult()
    {
    }

    public sealed record Saved : SaveResult;

    public sealed record Failed(string Reason) : SaveResult;
}

/// <summary>
/// The game's <c>settings.json</c> (U1-09). The launcher writes it here (this still rewrites the whole file from <see cref="GameSettings"/>, until #159 moves it onto <c>SettingsWriter</c>); the game writes only through <c>SettingsWriter</c>. The path and the schema are the game's own
/// (<see cref="SettingsLocation"/>, <see cref="GameSettings"/>), compiled into this project from the game's source.
/// </summary>
public sealed class SettingsFile(string? filePath)
{
    /// <summary>The path of the file, or null when the OS gives no per-user folder.</summary>
    public string? FilePath { get; } = filePath;

    /// <summary>The path for this machine.</summary>
    public static SettingsFile ForCurrentUser() => new(SettingsLocation.Resolve(SettingsEnvironment.Current()));

    /// <summary>The settings in the file, or the defaults when it is missing, unreadable or corrupt (it is never changed by reading).</summary>
    public GameSettings Read() => ReadChecked().Settings;

    /// <summary>Like <see cref="Read"/>, and also says whether a file exists but could not be read or parsed (the defaults are returned then).</summary>
    public (GameSettings Settings, bool Unreadable) ReadChecked()
    {
        if (FilePath is null)
        {
            return (new GameSettings(), false);
        }

        try
        {
            if (!File.Exists(FilePath))
            {
                return (new GameSettings(), false);
            }

            var parsed = GameSettings.TryParse(File.ReadAllText(FilePath));
            return parsed is null ? (new GameSettings(), true) : (parsed, false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (new GameSettings(), true);
        }
    }

    /// <summary>Writes the file atomically: a temp file in the same folder, then a replace. Creates missing folders.</summary>
    public SaveResult Save(GameSettings settings)
    {
        if (FilePath is null)
        {
            return new SaveResult.Failed("This system has no per-user folder to keep settings in.");
        }

        string? folder = Path.GetDirectoryName(FilePath);
        if (folder is null)
        {
            return new SaveResult.Failed("The settings path has no folder.");
        }

        string temp = Path.Combine(folder, $"{SettingsLocation.FileName}.{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(temp, settings.ToJson());
            File.Move(temp, FilePath, overwrite: true);
            return new SaveResult.Saved();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            return new SaveResult.Failed($"The settings could not be saved: {ex.Message}");
        }
    }

    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Leaving a stray temp file is harmless; the original error is what matters.
        }
    }
}
