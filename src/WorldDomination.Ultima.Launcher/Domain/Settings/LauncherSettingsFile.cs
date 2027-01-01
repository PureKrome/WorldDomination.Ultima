using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.Domain.Settings;

/// <summary>
/// Reads and writes the launcher's own <c>settings.json</c> in <c>&lt;root&gt;/world-domination.ultima</c>. The root is the game's
/// (<see cref="SettingsLocation.ResolveRoot"/>, U1-09). Writing is atomic (temp file, then replace).
/// </summary>
public sealed class LauncherSettingsFile(string? filePath)
{
    /// <summary>The path of the file, or null when the OS gives no per-user folder.</summary>
    public string? FilePath { get; } = filePath;

    /// <summary>The path for this machine.</summary>
    public static LauncherSettingsFile ForCurrentUser() => new(PathFor(SettingsEnvironment.Current()));

    /// <summary>The launcher settings path for an environment, or null when there is no per-user folder.</summary>
    public static string? PathFor(SettingsEnvironment environment)
    {
        string? root = SettingsLocation.ResolveRoot(environment);
        return root is null ? null : Path.Combine(root, SettingsLocation.ApplicationFolder, SettingsLocation.FileName);
    }

    /// <summary>The settings in the file, or the defaults when it is missing, unreadable or corrupt (it is never changed by reading).</summary>
    public LauncherSettings Read() => ReadChecked().Settings;

    /// <summary>Like <see cref="Read"/>, and also says whether a file exists but could not be read or parsed (the defaults are returned then).</summary>
    public (LauncherSettings Settings, bool Unreadable) ReadChecked()
    {
        if (FilePath is null)
        {
            return (new LauncherSettings(), false);
        }

        try
        {
            if (!File.Exists(FilePath))
            {
                return (new LauncherSettings(), false);
            }

            var parsed = LauncherSettings.TryParse(File.ReadAllText(FilePath));
            return parsed is null ? (new LauncherSettings(), true) : (parsed, false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (new LauncherSettings(), true);
        }
    }

    /// <summary>Writes the file atomically: a temp file in the same folder, then a replace. Creates missing folders.</summary>
    public SaveResult Save(LauncherSettings settings)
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
            try
            {
                File.Delete(temp);
            }
            catch (Exception deleteEx) when (deleteEx is IOException or UnauthorizedAccessException)
            {
                // Leaving a stray temp file is harmless; the original error is what matters.
            }

            return new SaveResult.Failed($"The launcher settings could not be saved: {ex.Message}");
        }
    }
}
