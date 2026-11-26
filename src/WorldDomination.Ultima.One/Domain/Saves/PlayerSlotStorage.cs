using System.Security.Cryptography;
using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>U1-07 numbered save slots in one launcher-selected, local directory.</summary>
/// <remarks>Writers cooperate through a named mutex. Do not concurrently reconfigure or externally edit the directory.</remarks>
public sealed partial class PlayerSlotStorage(string activeDirectory, string installDirectory)
{
    public const int SlotCount = 4;
    private const string BackupSuffix = ".bak";
    private readonly SaveDirectoryGuard _directory = new(activeDirectory, installDirectory);
    private readonly Lock _gate = new();

    public string ActiveDirectory => _directory.ActiveDirectory;

    public SaveSlot ReadSlot(int slot) => ReadSlot(slot, out _);

    /// <summary>Reads the roster entry and, only if playable, the original opaque record in one read.</summary>
    public SaveSlot ReadSlot(int slot, out PlayerRecord? record) =>
        ReadSlot(slot, out record, out _, captureOccupant: false);

    internal SaveSlot ReadForUpdate(int slot, out PlayerRecord? record, out SlotReplacementSnapshot? occupant) =>
        ReadSlot(slot, out record, out occupant, captureOccupant: true);

    private SaveSlot ReadSlot(int slot, out PlayerRecord? record, out SlotReplacementSnapshot? occupant,
        bool captureOccupant)
    {
        string name = SaveSlot.FileName(slot);
        record = null;
        occupant = null;
        lock (_gate)
        {
            try
            {
                if (!_directory.CheckActive(out string identity) || FindFile(name) is not { } path)
                {
                    return default;
                }

                using var stream = File.OpenRead(path);
                Span<byte> bytes = stackalloc byte[PlayerRecord.Size + 1];
                int count = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
                var entry = SaveSlot.Read(bytes[..count]);
                if (entry.Name is not null)
                {
                    if (captureOccupant)
                    {
                        occupant = new(slot, entry, identity, Path.GetFileName(path), Fingerprint(bytes[..count]));
                    }

                    record = new PlayerRecord(bytes[..count]);
                }
                return entry;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new(null, $"Cannot read slot {slot}: {ex.Message}");
            }
        }
    }

    // Q explicitly updates the loaded character, not whatever happens to occupy its slot now.
    internal SlotReplacementSnapshot UpdateSlot(PlayerRecord record, SlotReplacementSnapshot occupant,
        SlotSidecar sidecar)
    {
        ArgumentNullException.ThrowIfNull(sidecar);
        // Derive the next token from the bytes we commit, never from a subsequent disk read.
        SlotReplacementSnapshot next = new(occupant.Slot, SaveSlot.Read(record.Bytes), occupant.Directory,
            occupant.FileName, Fingerprint(record.Bytes));
        WriteSlot(occupant.Slot, record, SlotWriteDisposition.ReplaceConfirmed, occupant, sidecar);
        return next;
    }

    /// <summary>Reads the exact occupant to show in the confirmation prompt. Unsafe and unreadable files throw.</summary>
    public SlotReplacementSnapshot CaptureReplacement(int slot)
    {
        string name = SaveSlot.FileName(slot);
        lock (_gate)
        {
            if (!_directory.CheckActive(out string identity))
            {
                throw new IOException("The selected save slot no longer exists.");
            }

            using var lease = new PlayerSlotMutex(identity);
            CheckIdentity(identity);
            string path = FindFile(name) ?? throw new IOException("The selected save slot no longer exists.");
            using var stream = File.OpenRead(path);
            Span<byte> bytes = stackalloc byte[PlayerRecord.Size + 1];
            int count = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            stream.Position = 0;
            return new(slot, SaveSlot.Read(bytes[..count]), identity, Path.GetFileName(path), Fingerprint(stream));
        }
    }

    /// <summary>Commits the record or reports an error by throwing; never retries in another directory.</summary>
    /// <remarks>
    /// ReplaceConfirmed requires the snapshot that was shown and approved by the player. The sidecar is always
    /// written beside the record (U1-15, #160): with no <paramref name="sidecar"/> (a new or replaced character) an
    /// empty one with the record's identity, overwriting any existing file, which is kept as the <c>.bak</c>.
    /// </remarks>
    public void WriteSlot(int slot, PlayerRecord record, SlotWriteDisposition disposition,
        SlotReplacementSnapshot? approved = null, SlotSidecar? sidecar = null)
    {
        string name = SaveSlot.FileName(slot);
        ArgumentNullException.ThrowIfNull(record);
        if (disposition is not (SlotWriteDisposition.CreateNew or SlotWriteDisposition.ReplaceConfirmed))
        {
            throw new ArgumentOutOfRangeException(nameof(disposition));
        }

        if (disposition == SlotWriteDisposition.ReplaceConfirmed && (approved is null || approved.Slot != slot))
        {
            throw new IOException("Replacement requires confirmation of the current save slot.");
        }

        lock (_gate)
        {
            if (!_directory.CheckActive(out string identity))
            {
                if (disposition == SlotWriteDisposition.ReplaceConfirmed)
                {
                    throw new IOException("The confirmed save slot no longer exists.");
                }

                Directory.CreateDirectory(ActiveDirectory);
                if (!_directory.CheckActive(out identity))
                {
                    throw new IOException("The active save directory disappeared.");
                }
            }

            using var lease = new PlayerSlotMutex(identity);
            CheckIdentity(identity);
            string? existing = FindFile(name);
            if (disposition == SlotWriteDisposition.CreateNew && existing is not null)
            {
                throw new IOException("The save slot is occupied; replacement was not confirmed.");
            }

            if (disposition == SlotWriteDisposition.ReplaceConfirmed)
            {
                VerifyOccupant(identity, existing, approved);
            }

            string? stagedRecord = null;
            string? stagedBackup = null;
            using var companion = new SidecarCommit(this, identity, name, sidecar ?? SlotSidecar.Create(SlotIdentity.From(record)));
            try
            {
                using (var stream = CreateTemporary(out stagedRecord))
                {
                    stream.Write(record.Bytes);
                    stream.Flush(flushToDisk: true);
                }

                companion.Stage();
                if (existing is null)
                {
                    Recheck(identity, name, expected: null);
                    companion.Publish();
                    try
                    {
                        File.Move(stagedRecord, Path.Combine(ActiveDirectory, name), overwrite: false);
                    }
                    catch
                    {
                        companion.Rollback();
                        throw;
                    }
                }
                else
                {
                    string backupName = name + BackupSuffix;
                    Recheck(identity, name, existing);
                    string? backup = FindFile(backupName);
                    using (var source = File.OpenRead(existing))
                    using (var destination = CreateTemporary(out stagedBackup))
                    {
                        source.CopyTo(destination);
                        destination.Flush(flushToDisk: true);
                    }

                    // Stage the prior copy separately. A failed backup publication or final rename
                    // leaves the slot intact; don't use Windows ReplaceFile's partial-failure states.
                    Recheck(identity, name, existing);
                    VerifyOccupant(identity, existing, approved);
                    Recheck(identity, backupName, backup);
                    File.Move(stagedBackup, backup ?? Path.Combine(ActiveDirectory, backupName), overwrite: backup is not null);
                    stagedBackup = null;
                    Recheck(identity, name, existing);
                    VerifyOccupant(identity, existing, approved);
                    companion.Publish();
                    try
                    {
                        File.Move(stagedRecord, existing, overwrite: true);
                    }
                    catch
                    {
                        companion.Rollback();
                        throw;
                    }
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

    private void Recheck(string identity, string name, string? expected)
    {
        CheckIdentity(identity);
        if (!string.Equals(FindFile(name), expected, StringComparison.Ordinal))
        {
            throw new IOException("The save destination changed during the write.");
        }
    }

    private void CheckIdentity(string expected)
    {
        if (!_directory.CheckActive(out string actual) || !string.Equals(expected, actual, StringComparison.Ordinal))
        {
            throw new IOException("The active save directory changed during the operation.");
        }
    }

    private static void VerifyOccupant(string identity, string? path, SlotReplacementSnapshot? approved)
    {
        const string changed = "The confirmed save slot changed. Select it again before replacing it.";
        if (path is null || approved is null || identity != approved.Directory || Path.GetFileName(path) != approved.FileName)
        {
            throw new IOException(changed);
        }

        using var stream = File.OpenRead(path);
        if (Fingerprint(stream) != approved.Fingerprint)
        {
            throw new IOException(changed);
        }
    }

    private static string Fingerprint(Stream stream) => Convert.ToHexString(SHA256.HashData(stream));
    private static string Fingerprint(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private FileStream CreateTemporary(out string path)
    {
        if (!_directory.CheckActive())
        {
            throw new DirectoryNotFoundException("The active save directory disappeared.");
        }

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
            {
                File.Delete(path);
            }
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
            {
                continue;
            }

            if (result is not null)
            {
                throw new IOException($"Ambiguous save file name: '{name}'.");
            }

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
