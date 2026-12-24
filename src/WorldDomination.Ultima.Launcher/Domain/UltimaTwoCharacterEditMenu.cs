using SaveDirectoryGuard = WorldDomination.Ultima.One.Domain.Saves.SaveDirectoryGuard;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>A character as read from <c>PLAYER</c>: its name, the value of every editable field by <see cref="PlayerField.Id"/>, and the exact record it was read from.</summary>
/// <param name="Name">The character name as stored.</param>
/// <param name="Values">The values.</param>
/// <param name="Record">The record bytes read; a save is refused when the file no longer holds exactly these.</param>
public sealed record PlayerSnapshot(string Name, IReadOnlyDictionary<string, int> Values, byte[] Record);

/// <summary>
/// The launcher's "Edit character" action for Ultima II, between game sessions. Ultima II keeps one character in one file, <c>PLAYER</c>, in the save folder the game's
/// <c>--check</c> reported, so there is no slot to choose. A save re-reads the file and refuses when it changed since it was loaded (a running game saved), checks the
/// values with <see cref="PlayerEditor"/>, keeps a <c>PLAYER.bak</c> of the old file and replaces <c>PLAYER</c> through a staged write. Only the 0x100-byte record is
/// rewritten; the tail of the file stays (<see cref="PlayerRecord.WriteInto"/>). The original install is never written to.
/// </summary>
public sealed class UltimaTwoCharacterEditMenu
{
    private const string FileName = "PLAYER";
    private readonly string _saveDirectory;

    private UltimaTwoCharacterEditMenu(string saveDirectory) => _saveDirectory = saveDirectory;

    /// <summary>Opens the save folder the game's <c>--check</c> reported. Never throws.</summary>
    /// <param name="saveDirectory">The save folder.</param>
    /// <param name="gameDirectory">The original install folder, which saves may never go into.</param>
    /// <param name="error">Why the folder cannot be used, or null.</param>
    /// <returns>The menu, or null when the folders are not usable.</returns>
    public static UltimaTwoCharacterEditMenu? TryOpen(string saveDirectory, string gameDirectory, out string? error)
    {
        try
        {
            var guard = new SaveDirectoryGuard(saveDirectory, gameDirectory);
            error = null;
            return new UltimaTwoCharacterEditMenu(guard.ActiveDirectory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            error = $"The save folder cannot be used: {ex.Message}";
            return null;
        }
    }

    /// <summary>Reads the character for editing.</summary>
    /// <param name="problem">Why there is no character, or null.</param>
    /// <returns>The character, or null when there is none or the file cannot be read.</returns>
    public PlayerSnapshot? Load(out string? problem)
    {
        var read = ReadFile(out string? path, out problem);
        if (read is null)
        {
            return null;
        }

        if (read[0] == 0)
        {
            problem = path is null ? "There is no character yet. Start Ultima II and press C to create one." : "The PLAYER file holds no character. Start Ultima II and press C to create one.";
            return null;
        }

        problem = null;
        return new PlayerSnapshot(
            PlayerEditor.ReadName(read),
            PlayerFields.All.ToDictionary(field => field.Id, field => PlayerEditor.Read(read, field), StringComparer.OrdinalIgnoreCase),
            read);
    }

    /// <summary>Writes the name and the fields whose value differs from what was loaded.</summary>
    /// <param name="loaded">The character as loaded.</param>
    /// <param name="name">The name now chosen.</param>
    /// <param name="chosen">The values now chosen, by field id; a field not in it is unchanged.</param>
    /// <returns>Applied (also when nothing changed, with no write), Rejected with the sentences to show, or Failed.</returns>
    public PlayerEditResult Save(PlayerSnapshot loaded, string name, IReadOnlyDictionary<string, int> chosen)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(chosen);
        var edit = PlayerEdit.Empty;
        foreach (var (id, value) in chosen)
        {
            if (!loaded.Values.TryGetValue(id, out int before) || before != value)
            {
                edit = edit.With(id, value);
            }
        }

        if (!string.Equals(name.Trim(), loaded.Name, StringComparison.Ordinal))
        {
            edit = edit.WithName(name.Trim());
        }

        if (edit.IsEmpty)
        {
            return new PlayerEditResult.Applied(loaded.Record);
        }

        var edited = PlayerEditor.Apply(loaded.Record, edit);
        if (edited is not PlayerEditResult.Applied applied)
        {
            return edited;
        }

        try
        {
            return Write(loaded, applied);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new PlayerEditResult.Failed($"The PLAYER file could not be written: {ex.Message}");
        }
    }

    private PlayerEditResult Write(PlayerSnapshot loaded, PlayerEditResult.Applied applied)
    {
        string? path = FindFile(out string? problem);
        if (path is null)
        {
            return new PlayerEditResult.Failed(problem ?? "The PLAYER file is gone.");
        }

        byte[] existing = File.ReadAllBytes(path);
        var current = new byte[PlayerRecord.RecordSize];
        existing.AsSpan(0, Math.Min(existing.Length, current.Length)).CopyTo(current);
        if (!current.AsSpan().SequenceEqual(loaded.Record))
        {
            return new PlayerEditResult.Failed("The PLAYER file changed since it was loaded (is the game running?). Close the window, close the game and open it again.");
        }

        PlayerRecord.TryRead(applied.Record, out var record);
        string staged = path + ".tmp";
        File.Copy(path, path + ".bak", overwrite: true);
        File.WriteAllBytes(staged, record!.WriteInto(existing));
        File.Move(staged, path, overwrite: true);
        return applied;
    }

    // The record as the game reads it: a file shorter than a record is padded with zeros. Null (with a reason) only when the file cannot be used.
    private byte[]? ReadFile(out string? path, out string? problem)
    {
        path = FindFile(out problem);
        if (problem is not null)
        {
            return null;
        }

        if (path is null)
        {
            return new byte[PlayerRecord.RecordSize];
        }

        try
        {
            var padded = new byte[PlayerRecord.RecordSize];
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            stream.ReadAtLeast(padded, padded.Length, throwOnEndOfStream: false);
            return padded;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problem = $"The PLAYER file could not be read: {ex.Message}";
            return null;
        }
    }

    // The file whose name matches PLAYER ignoring letter case: null with no problem when there is none, null with a problem when two match.
    private string? FindFile(out string? problem)
    {
        problem = null;
        if (!Directory.Exists(_saveDirectory))
        {
            return null;
        }

        var matches = Directory.EnumerateFiles(_saveDirectory)
            .Where(file => string.Equals(Path.GetFileName(file), FileName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (matches.Count > 1)
        {
            problem = "More than one PLAYER file differs only by letter case.";
            return null;
        }

        return matches.Count == 1 ? matches[0] : null;
    }
}
