using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.Domain.Characters;

/// <summary>One save slot as the "Edit character" list shows it.</summary>
/// <param name="Slot">1 to <see cref="PlayerSlotStorage.SlotCount"/>.</param>
/// <param name="Name">The character name, or null when the slot is empty or unusable.</param>
/// <param name="Problem">Why the slot cannot be edited, or null when it is usable or empty.</param>
public sealed record CharacterSlotLine(int Slot, string? Name, string? Problem)
{
    /// <summary>Gets a value indicating whether the slot holds a character that can be edited.</summary>
    public bool CanEdit => Name is not null;

    /// <summary>Gets the text for the slot list.</summary>
    public string Text => Name is not null ? $"{Slot}: {Name}" : $"{Slot}: {Problem ?? "(empty)"}";
}

/// <summary>A character as read from a slot: its name and the current value of every editable field, by <see cref="CharacterField.Id"/>.</summary>
/// <param name="Name">The character name, which an edit never changes.</param>
/// <param name="Values">The values.</param>
/// <param name="Identity">The name and seed word of the character that was read; a save to a slot that now holds another character is refused.</param>
public sealed record CharacterSnapshot(string Name, IReadOnlyDictionary<string, int> Values, SlotIdentity Identity);

/// <summary>
/// The launcher's "Edit character" action (U1-18, #165), between game sessions: lists the save slots, reads a character and writes the changed fields back
/// with <see cref="CharacterSlotEditor"/>, which is the staged write OUT <c>Q</c> uses (U1-07) and the same <see cref="CharacterEditor"/> the in-game
/// overlay uses, so both write the same bytes. Only fields the player changed are sent, so every other byte of the record stays as it was.
/// </summary>
public sealed class CharacterEditMenu
{
    private readonly PlayerSlotStorage _storage;

    /// <summary>Initializes a new instance of the <see cref="CharacterEditMenu"/> class.</summary>
    /// <param name="storage">The game's save directory.</param>
    public CharacterEditMenu(PlayerSlotStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    /// <summary>Opens the save directory the game's <c>--check</c> reported. Never throws.</summary>
    /// <param name="saveDirectory">The save folder.</param>
    /// <param name="gameDirectory">The original install folder, which saves may never go into.</param>
    /// <param name="error">Why the folder cannot be used, or null.</param>
    /// <returns>The menu, or null when the folders are not usable.</returns>
    public static CharacterEditMenu? TryOpen(string saveDirectory, string gameDirectory, out string? error)
    {
        try
        {
            error = null;
            return new CharacterEditMenu(new PlayerSlotStorage(saveDirectory, gameDirectory));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            error = $"The save folder cannot be used: {ex.Message}";
            return null;
        }
    }

    /// <summary>Reads the four slots. A slot that cannot be read shows why.</summary>
    /// <returns>One line per slot.</returns>
    public IReadOnlyList<CharacterSlotLine> Slots() =>
        [.. Enumerable.Range(1, PlayerSlotStorage.SlotCount).Select(slot =>
        {
            var entry = _storage.ReadSlot(slot);
            return new CharacterSlotLine(slot, entry.Name, entry.Problem);
        })];

    /// <summary>Reads a character for editing.</summary>
    /// <param name="slot">1 to <see cref="PlayerSlotStorage.SlotCount"/>.</param>
    /// <param name="problem">Why there is no character, or null.</param>
    /// <returns>The character, or null when the slot is empty or unusable.</returns>
    public CharacterSnapshot? Load(int slot, out string? problem)
    {
        var entry = _storage.ReadSlot(slot, out var record);
        if (record is null || entry.Name is null)
        {
            problem = entry.Problem ?? $"Slot {slot} has no character.";
            return null;
        }

        problem = null;
        return new CharacterSnapshot(
            entry.Name,
            CharacterFields.All.ToDictionary(field => field.Id, field => CharacterEditor.Read(record.Bytes, field), StringComparer.OrdinalIgnoreCase),
            SlotIdentity.From(record));
    }

    /// <summary>Writes the fields whose value differs from what was loaded.</summary>
    /// <param name="slot">The slot the character was loaded from.</param>
    /// <param name="loaded">The values as loaded.</param>
    /// <param name="chosen">The values now chosen, by field id; a field not in it is unchanged.</param>
    /// <returns>Applied (also when nothing changed, with no write), Rejected with the sentences to show, or Failed.</returns>
    public CharacterEditResult Save(int slot, CharacterSnapshot loaded, IReadOnlyDictionary<string, int> chosen)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        ArgumentNullException.ThrowIfNull(chosen);
        var edit = CharacterEdit.Empty;
        foreach (var (id, value) in chosen)
        {
            if (!loaded.Values.TryGetValue(id, out int before) || before != value)
            {
                edit = edit.With(id, value);
            }
        }

        return edit.IsEmpty ? new CharacterEditResult.Applied() : CharacterSlotEditor.Edit(_storage, slot, edit, loaded.Identity);
    }
}
