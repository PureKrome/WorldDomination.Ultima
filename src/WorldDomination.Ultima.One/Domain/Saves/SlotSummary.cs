namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// What the save slot details panel shows for one slot: its state under the GEN roster rules, the decoded character when usable, the
/// roster problem text when not, and the file's last write time (the original records no play time).
/// </summary>
/// <param name="Slot">The slot number, 1 to 4.</param>
/// <param name="State">Empty, usable or unusable.</param>
/// <param name="Character">The decoded record, or null unless <paramref name="State"/> is <see cref="SlotState.Usable"/>.</param>
/// <param name="Problem">Why the slot is unusable (the roster text), or null.</param>
/// <param name="Modified">The file's last write time, or null when there is no file or it cannot be read.</param>
public sealed record SlotSummary(int Slot, SlotState State, SlotCharacter? Character, string? Problem, DateTimeOffset? Modified);
