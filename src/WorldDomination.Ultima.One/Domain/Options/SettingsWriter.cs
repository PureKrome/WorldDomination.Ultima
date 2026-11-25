using System.Text.Json;
using System.Text.Json.Nodes;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>
/// The only way the game writes <c>settings.json</c> (auto-save, U1-11). It changes just the given options and keeps every other property, then
/// writes a temporary file beside the target and moves it into place, so a failed write leaves the old file. A file that exists but cannot be read
/// or is not a JSON object is never overwritten. Comments in an existing file are not kept when it is rewritten.
/// </summary>
public sealed class SettingsWriter(string? filePath, ISettingsFileSystem fileSystem)
{
    private static readonly JsonWriterOptions OutputOptions = new() { Indented = true };

    /// <summary>The path of the file, or null when the OS gives no per-user folder.</summary>
    public string? FilePath { get; } = filePath;

    /// <summary>Writes through the real disk.</summary>
    public static SettingsWriter ForDisk(string? filePath) => new(filePath, new DiskSettingsFileSystem());

    /// <summary>Saves option values. A null value removes the property, so the default applies again.</summary>
    /// <param name="descriptor">The validated descriptor; only its options may be written, each with a legal value.</param>
    /// <param name="changes">New values by option id.</param>
    public WriteResult Write(OptionsDescriptor descriptor, IReadOnlyDictionary<string, OptionValue?> changes)
    {
        if (FilePath is null)
        {
            return new WriteResult.Failed("This system has no per-user folder to keep settings in.");
        }

        var checkedChanges = CheckChanges(descriptor, changes, out string? problem);
        if (checkedChanges is null)
        {
            return new WriteResult.Failed(problem ?? "The settings are not valid.");
        }

        var document = ReadExisting(FilePath, out problem);
        if (document is null)
        {
            return new WriteResult.Failed(problem ?? "The settings file could not be read.");
        }

        Apply(document, checkedChanges);
        return Save(FilePath, Render(document));
    }

    private static string Render(JsonObject document)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, OutputOptions))
        {
            document.WriteTo(writer);
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    private static Dictionary<string, OptionValue?>? CheckChanges(
        OptionsDescriptor descriptor,
        IReadOnlyDictionary<string, OptionValue?> changes,
        out string? problem)
    {
        problem = null;
        var result = new Dictionary<string, OptionValue?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, value) in changes)
        {
            var option = descriptor.Find(id);
            if (option is null)
            {
                problem = $"'{id}' is not an option of this game.";
                return null;
            }

            OptionValue? normalized = null;
            if (value is not null && !option.TryNormalize(value, out normalized))
            {
                problem = $"The value for '{id}' is not legal.";
                return null;
            }

            result[option.Id] = normalized;
        }

        return result;
    }

    // A missing, empty or whitespace-only file starts empty (the reader treats it as defaults too); one that exists but cannot be read or parsed is refused so the player's file is never lost.
    private JsonObject? ReadExisting(string path, out string? problem)
    {
        problem = null;
        try
        {
            string? text = fileSystem.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(text))
            {
                return SettingsDocument.Empty();
            }

            var parsed = SettingsDocument.TryParse(text);
            problem = parsed is null ? "The settings file exists but is not a JSON object, so it was left as it is." : null;
            return parsed;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problem = $"The settings file could not be read, so it was left as it is: {ex.Message}";
            return null;
        }
    }

    private static void Apply(JsonObject document, Dictionary<string, OptionValue?> changes)
    {
        foreach (var (id, value) in changes)
        {
            // The file may spell the name with other letters; replace that property rather than add a second.
            string existing = document.Select(pair => pair.Key).FirstOrDefault(key => string.Equals(key, id, StringComparison.OrdinalIgnoreCase)) ?? id;
            if (value is null)
            {
                document.Remove(existing);
            }
            else
            {
                document[existing] = SettingsDocument.ToNode(value);
            }
        }
    }

    private WriteResult Save(string path, string text)
    {
        string? folder = Path.GetDirectoryName(path);
        if (folder is null)
        {
            return new WriteResult.Failed("The settings path has no folder.");
        }

        string temp = Path.Combine(folder, $"{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            fileSystem.CreateDirectory(folder);
            fileSystem.WriteAllText(temp, text);
            fileSystem.Replace(temp, path);
            return new WriteResult.Written();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            return new WriteResult.Failed($"The settings could not be saved: {ex.Message}");
        }
    }

    private void TryDelete(string file)
    {
        try
        {
            fileSystem.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A stray temporary file is harmless; the original error is what matters.
        }
    }
}
