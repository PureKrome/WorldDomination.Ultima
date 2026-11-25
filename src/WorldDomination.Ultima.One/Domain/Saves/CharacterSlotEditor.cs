namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// Edits a character in a save slot file (the launcher's "Edit character" action, U1-18): reads the slot, applies the edit with
/// <see cref="CharacterEditor"/> and writes it back through <see cref="PlayerSlotStorage"/>, the same staged write OUT <c>Q</c> uses (U1-07), with
/// the slot's sidecar (U1-15) kept. The caller should make sure the game is not running: a running game holds its own copy of the record, and its next <c>Q</c> is refused
/// because the slot changed (<see cref="PlayerSlotStorage"/> verifies the occupant), so the edit stays on disk.
/// </summary>
public static class CharacterSlotEditor
{
    /// <summary>Edits one slot.</summary>
    /// <param name="storage">The save directory.</param>
    /// <param name="slot">1 to <see cref="PlayerSlotStorage.SlotCount"/>.</param>
    /// <param name="edit">The edit.</param>
    /// <param name="expected">The character the player was shown, when known; a slot that now holds another one is refused.</param>
    /// <returns>Applied when the slot was rewritten; Rejected when a value is not legal; Failed when the slot could not be read or written.</returns>
    public static CharacterEditResult Edit(PlayerSlotStorage storage, int slot, CharacterEdit edit, SlotIdentity? expected = null)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(edit);
        try
        {
            var entry = storage.ReadForUpdate(slot, out var record, out var occupant);
            if (record is null || occupant is null)
            {
                return new CharacterEditResult.Failed(entry.Problem ?? $"Slot {slot} has no character.");
            }

            if (expected is { } shown && shown != SlotIdentity.From(record))
            {
                return new CharacterEditResult.Failed("The slot now holds a different character. Open it again.");
            }

            var result = CharacterEditor.Apply(record, edit, out var edited);
            if (edited is null)
            {
                return result;
            }

            storage.UpdateSlot(edited, occupant, storage.ReadSidecar(slot, record));
            return new CharacterEditResult.Applied();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new CharacterEditResult.Failed(ex.Message);
        }
    }
}
