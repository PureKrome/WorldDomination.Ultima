namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// A set of new values for <see cref="CharacterFields"/>, by field id. It holds only what the player changed; every other byte of the record
/// stays as it is. Immutable: <see cref="With"/> returns a new edit.
/// </summary>
public sealed class CharacterEdit
{
    private readonly Dictionary<string, int> _values;

    private CharacterEdit(Dictionary<string, int> values)
    {
        _values = values;
    }

    /// <summary>Gets an edit that changes nothing.</summary>
    public static CharacterEdit Empty { get; } = new([]);

    /// <summary>Gets the field ids and new values, in no particular order.</summary>
    public IReadOnlyDictionary<string, int> Values => _values;

    /// <summary>Gets a value indicating whether the edit changes nothing.</summary>
    public bool IsEmpty => _values.Count == 0;

    /// <summary>Returns an edit that also sets <paramref name="id"/> to <paramref name="value"/> (replacing an earlier value for it).</summary>
    /// <param name="id">A <see cref="CharacterField.Id"/>; an unknown id is rejected when the edit is applied, not here.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The new edit.</returns>
    public CharacterEdit With(string id, int value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        var copy = new Dictionary<string, int>(_values, StringComparer.OrdinalIgnoreCase) { [id] = value };
        return new(copy);
    }
}
