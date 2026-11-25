using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Saves;

public sealed partial class PlayerSlotStorage
{
    /// <summary>
    /// Reads one slot for the save slot details panel. Pure read: it goes through <see cref="ReadSlot(int, out PlayerRecord?)"/>, so a slot is
    /// usable, unusable or empty by exactly the GEN roster rules, and then looks up the file's last write time. No file is created,
    /// replaced, backed up or touched.
    /// </summary>
    /// <param name="slot">The slot number, 1 to <see cref="SlotCount"/>.</param>
    /// <returns>The summary.</returns>
    public SlotSummary ReadSummary(int slot)
    {
        var entry = ReadSlot(slot, out var record);
        if (entry.Name is null && entry.Problem is null)
        {
            return new(slot, SlotState.Empty, null, null, null);
        }

        var modified = ModifiedTime(SaveSlot.FileName(slot));
        var character = record is null ? null : SlotCharacter.Decode(record.Bytes);
        return character is null
            ? new(slot, SlotState.Unusable, null, entry.Problem ?? "Invalid save", modified)
            : new(slot, SlotState.Usable, character, null, modified);
    }

    private DateTimeOffset? ModifiedTime(string name)
    {
        lock (_gate)
        {
            try
            {
                return FindFile(name) is { } path ? new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero) : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
