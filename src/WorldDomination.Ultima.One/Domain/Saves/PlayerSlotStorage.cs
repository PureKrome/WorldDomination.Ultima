using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>U1-07 numbered save slots in one launcher-selected, local directory.</summary>
/// <remarks>Share one instance in the host. Do not concurrently reconfigure or externally edit its directory.</remarks>
public sealed class PlayerSlotStorage(string activeDirectory, string installDirectory)
{
    public const int SlotCount = 4;
    private const string BackupSuffix = ".bak";
    private readonly SaveDirectoryGuard _directory = new(activeDirectory, installDirectory);
    private readonly Lock _gate = new();

    public string ActiveDirectory => _directory.ActiveDirectory;

    public SaveSlot ReadSlot(int slot) => ReadSlot(slot, out _);

    /// <summary>Reads the roster entry and, only if playable, the original opaque record in one read.</summary>
    public SaveSlot ReadSlot(int slot, out PlayerRecord? record)
    {
        string name = SaveSlot.FileName(slot);
        record = null;
        lock (_gate)
        {
            try
            {
                if (!_directory.CheckActive() || FindFile(name) is not { } path)
                    return default;

                using var stream = File.OpenRead(path);
                Span<byte> bytes = stackalloc byte[PlayerRecord.Size + 1];
                int count = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
                var entry = SaveSlot.Read(bytes[..count]);
                if (entry.Name is not null)
                    record = new PlayerRecord(bytes[..count]);
                return entry;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new(null, $"Cannot read slot {slot}: {ex.Message}");
            }
        }
    }

    /// <summary>Commits the record or reports an error by throwing; never retries in another directory.</summary>
    /// <remarks>Use ReplaceConfirmed only after the player has approved replacing this slot.</remarks>
    public void WriteSlot(int slot, PlayerRecord record, SlotWriteDisposition disposition)
    {
        string name = SaveSlot.FileName(slot);
        ArgumentNullException.ThrowIfNull(record);
        if (disposition is not (SlotWriteDisposition.CreateNew or SlotWriteDisposition.ReplaceConfirmed))
            throw new ArgumentOutOfRangeException(nameof(disposition));

        lock (_gate)
        {
            if (!_directory.CheckActive())
            {
                if (disposition == SlotWriteDisposition.ReplaceConfirmed)
                    throw new IOException("The confirmed save slot no longer exists.");
                Directory.CreateDirectory(ActiveDirectory);
                _ = _directory.CheckActive();
            }

            string? existing = FindFile(name);
            if (disposition == SlotWriteDisposition.CreateNew && existing is not null)
                throw new IOException("The save slot is occupied; replacement was not confirmed.");
            if (disposition == SlotWriteDisposition.ReplaceConfirmed && existing is null)
                throw new IOException("The confirmed save slot no longer exists.");

            string? stagedRecord = null;
            string? stagedBackup = null;
            try
            {
                using (var stream = CreateTemporary(out stagedRecord))
                {
                    stream.Write(record.Bytes);
                    stream.Flush(flushToDisk: true);
                }

                if (existing is null)
                {
                    Recheck(name, expected: null);
                    File.Move(stagedRecord, Path.Combine(ActiveDirectory, name), overwrite: false);
                }
                else
                {
                    string backupName = name + BackupSuffix;
                    Recheck(name, existing);
                    string? backup = FindFile(backupName);
                    using (var source = File.OpenRead(existing))
                    using (var destination = CreateTemporary(out stagedBackup))
                    {
                        source.CopyTo(destination);
                        destination.Flush(flushToDisk: true);
                    }

                    // Stage the prior copy separately. A failed backup publication or final rename
                    // leaves the slot intact; don't use Windows ReplaceFile's partial-failure states.
                    Recheck(name, existing);
                    Recheck(backupName, backup);
                    File.Move(stagedBackup, backup ?? Path.Combine(ActiveDirectory, backupName), overwrite: backup is not null);
                    stagedBackup = null;
                    Recheck(name, existing);
                    File.Move(stagedRecord, existing, overwrite: true);
                }
                stagedRecord = null;
            }
            finally
            {
                DeleteTemporary(stagedRecord);
                DeleteTemporary(stagedBackup);
            }
        }
    }

    private void Recheck(string name, string? expected)
    {
        if (!_directory.CheckActive() || !string.Equals(FindFile(name), expected, StringComparison.Ordinal))
            throw new IOException("The save destination changed during the write.");
    }

    private FileStream CreateTemporary(out string path)
    {
        if (!_directory.CheckActive())
            throw new DirectoryNotFoundException("The active save directory disappeared.");
        string uniquePath = Path.Combine(ActiveDirectory, $".slot-{Guid.NewGuid():N}.tmp");
        var stream = new FileStream(uniquePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        path = uniquePath;
        return stream;
    }

    private void DeleteTemporary(string? path)
    {
        try
        {
            if (path is not null && _directory.CheckActive())
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A cleanup error must not mask the original failure.
        }
    }

    private string? FindFile(string name)
    {
        string? result = null;
        foreach (string entry in Directory.EnumerateFileSystemEntries(ActiveDirectory))
        {
            if (!string.Equals(Path.GetFileName(entry), name, StringComparison.OrdinalIgnoreCase))
                continue;
            if (result is not null)
                throw new IOException($"Ambiguous save file name: '{name}'.");
            result = entry;
        }

        if (result is not null &&
            (SaveDirectoryGuard.GetAttributes(result) is not { } attributes ||
             (attributes & (FileAttributes.ReparsePoint | FileAttributes.Directory | FileAttributes.Device)) != 0))
        {
            throw new IOException($"Not a regular save file: '{result}'.");
        }
        return result;
    }

}
