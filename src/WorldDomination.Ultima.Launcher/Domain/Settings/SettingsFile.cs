using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Options;
using TwoSettings = WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.Domain.Settings;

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
/// The game's <c>settings.json</c> (U1-09). The launcher and the game both write it only through <see cref="SettingsWriter"/> (temp file, then replace; keys
/// this code does not know are kept; a file that cannot be read is never overwritten). The path and the schema are the game's own
/// (<see cref="SettingsLocation"/>, <see cref="GameSettings"/>), compiled into this project from the game's source.
/// </summary>
public sealed class SettingsFile(string? filePath)
{
    internal static readonly OptionsDescriptor GameDirectoryDescriptor = new()
    {
        SchemaVersion = OptionsDescriptor.CurrentSchemaVersion,
        Game = GameCatalog.UltimaOneId,
        Options =
        [
            new OptionDescriptor
            {
                Id = "gameDirectory",
                Label = "Game directory",
                Kind = OptionKind.Folder,
                Scope = OptionScope.LauncherOnly
            }
        ]
    };

    private readonly SettingsWriter _writer = SettingsWriter.ForDisk(filePath);
    private readonly object _writeLock = new();

    /// <summary>The path of the file, or null when the OS gives no per-user folder.</summary>
    public string? FilePath { get; } = filePath;

    /// <summary>The path for this machine.</summary>
    public static SettingsFile ForCurrentUser() => new(SettingsLocation.Resolve(SettingsEnvironment.Current()));

    /// <summary>The Ultima II port's <c>settings.json</c> for this machine (U2-L4): the same <c>gameDirectory</c> key, kept next to the port's other keys, which are never touched.</summary>
    public static SettingsFile ForUltimaTwo() => new(TwoSettings.SettingsLocation.Resolve(TwoSettings.SettingsEnvironment.Current()));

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

    /// <summary>The file text, or null when there is no file or it cannot be read.</summary>
    public string? ReadText()
    {
        if (FilePath is null)
        {
            return null;
        }

        try
        {
            return File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Saves the game folder (null or blank removes it, so detection applies again). Every other key is kept.</summary>
    public SaveResult SaveGameDirectory(string? folder) =>
        SaveOptions(GameDirectoryDescriptor, new Dictionary<string, OptionValue?> { ["gameDirectory"] = string.IsNullOrWhiteSpace(folder) ? null : new OptionValue.Text(folder) });

    /// <summary>Saves option values through <see cref="SettingsWriter"/>, one write at a time; a null value removes the property so the default applies.</summary>
    public SaveResult SaveOptions(OptionsDescriptor descriptor, IReadOnlyDictionary<string, OptionValue?> changes)
    {
        // Writes are one at a time (a write reads the file, changes it and replaces it), so two quick changes cannot lose an update.
        lock (_writeLock)
        {
            return _writer.Write(descriptor, changes) switch
            {
                WriteResult.Failed failed => new SaveResult.Failed(failed.Reason),
                _ => new SaveResult.Saved()
            };
        }
    }
}
