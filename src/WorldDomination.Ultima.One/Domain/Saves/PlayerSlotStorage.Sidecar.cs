using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Saves;

// U1-15 slot sidecars: PLAYERn.U1.json beside the record, committed with it under the U1-07 rules.
public sealed partial class PlayerSlotStorage
{
    private const string SidecarBackupSuffix = SlotSidecar.FileSuffix + BackupSuffix;

    /// <summary>
    /// Loads the sidecar for the record's character. A missing, foreign, unreadable or unreachable file yields
    /// an empty sidecar; the file itself is never changed or deleted by reading.
    /// </summary>
    internal SlotSidecar ReadSidecar(int slot, PlayerRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var identity = SlotIdentity.From(record);
        lock (_gate)
        {
            try
            {
                if (_directory.CheckActive(out _) && FindFile(SaveSlot.FileName(slot) + SlotSidecar.FileSuffix) is { } path
                    && TryReadSidecar(path, identity, out var sidecar) == SidecarStatus.Usable)
                {
                    return sidecar!;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // An unreachable sidecar is optional data: start empty and leave the file alone.
            }
        }

        return SlotSidecar.Create(identity);
    }

    private static SidecarStatus TryReadSidecar(string path, SlotIdentity identity, out SlotSidecar? sidecar)
    {
        sidecar = null;
        using var stream = File.OpenRead(path);
        if (stream.Length > SlotSidecar.MaximumBytes)
        {
            return SidecarStatus.Unreadable;
        }

        byte[] bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        return SlotSidecar.Parse(bytes, identity, out sidecar);
    }

    /// <summary>
    /// The sidecar half of one slot write. It stages the new file and a copy of the old one up front, publishes
    /// just before the record's final rename, and restores the old file if that rename fails.
    /// </summary>
    private sealed class SidecarCommit : IDisposable
    {
        private readonly PlayerSlotStorage _storage;
        private readonly string _identityToken, _name, _backupName;
        private readonly SlotSidecar? _sidecar;
        private readonly string? _existing;
        private readonly bool _active, _replacing;
        private string? _stagedNew, _stagedBackup, _publishedBackup;
        private bool _committed;

        internal SidecarCommit(PlayerSlotStorage storage, string identityToken, string recordName, SlotSidecar? sidecar,
            bool replacing)
        {
            _storage = storage;
            _identityToken = identityToken;
            _name = recordName + SlotSidecar.FileSuffix;
            _backupName = recordName + SidecarBackupSuffix;
            _sidecar = sidecar;
            _replacing = replacing;
            try
            {
                _existing = storage.FindFile(_name);
                if (_existing is not null)
                {
                    using var probe = File.OpenRead(_existing); // Locked or denied: cannot be replaced, so skip it.
                }

                // Owner rule (#160): an existing sidecar is always overwritten, whatever its state (foreign, corrupt,
                // unknown or newer schema). ReadSidecar already gave the caller a fresh sidecar for an unusable file,
                // and the old file is kept as the .bak under the U1-07 rules.
                _active = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A broken optional sidecar (directory, link, ambiguous name, locked) must never block saving the record.
                _existing = null;
                _active = false;
            }
        }

        // Retiring (a replaced character, no sidecar given) has work only when a file exists, whoever it belongs to:
        // a replaced character must not inherit it, and it is kept as the previous version.
        private bool Retiring => _sidecar is null && _existing is not null && _replacing;
        private bool Writing => _sidecar is not null && _active;

        internal void Stage()
        {
            if (Writing)
            {
                using var stream = _storage.CreateTemporary(out _stagedNew);
                stream.Write(_sidecar!.ToUtf8());
                stream.Flush(flushToDisk: true);
            }

            if ((Writing || Retiring) && _existing is not null)
            {
                using var source = File.OpenRead(_existing);
                using var destination = _storage.CreateTemporary(out _stagedBackup);
                source.CopyTo(destination);
                destination.Flush(flushToDisk: true);
            }
        }

        internal void Publish()
        {
            if (!Writing && !Retiring)
            {
                return;
            }

            _storage.Recheck(_identityToken, _name, _existing);
            string? backup = _storage.FindFile(_backupName);
            if (_stagedBackup is not null)
            {
                File.Move(_stagedBackup, backup ?? Path.Combine(_storage.ActiveDirectory, _backupName), overwrite: backup is not null);
                _stagedBackup = null;
                _publishedBackup = _storage.FindFile(_backupName);
            }

            _committed = true;
            if (Writing)
            {
                File.Move(_stagedNew!, _existing ?? Path.Combine(_storage.ActiveDirectory, _name), overwrite: _existing is not null);
                _stagedNew = null;
            }
            else
            {
                File.Delete(_existing!);
            }
        }

        /// <summary>Puts the pre-write sidecar state back after the record rename failed. Best effort.</summary>
        internal void Rollback()
        {
            if (!_committed)
            {
                return;
            }

            try
            {
                string target = _existing ?? Path.Combine(_storage.ActiveDirectory, _name);
                if (_existing is not null && _publishedBackup is not null)
                {
                    File.Copy(_publishedBackup, target, overwrite: true);
                }
                else if (File.Exists(target))
                {
                    File.Delete(target);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Keep the original failure; the previous version is still in the .bak.
            }
        }

        public void Dispose()
        {
            _storage.DeleteTemporary(_stagedNew);
            _storage.DeleteTemporary(_stagedBackup);
        }
    }
}
