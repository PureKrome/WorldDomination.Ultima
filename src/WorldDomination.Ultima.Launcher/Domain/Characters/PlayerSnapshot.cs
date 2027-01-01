using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.Domain.Characters;

/// <summary>A character as read from <c>PLAYER</c>: its name, the value of every editable field by <see cref="PlayerField.Id"/>, and the exact record it was read from.</summary>
/// <param name="Name">The character name as stored.</param>
/// <param name="Values">The values.</param>
/// <param name="Record">The record bytes read; a save is refused when the file no longer holds exactly these.</param>
public sealed record PlayerSnapshot(string Name, IReadOnlyDictionary<string, int> Values, byte[] Record);
