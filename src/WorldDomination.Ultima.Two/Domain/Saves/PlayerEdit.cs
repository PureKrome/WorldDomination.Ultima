namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// A set of new values for <see cref="PlayerFields"/> (by field id) and, optionally, a new name. It holds only what the player changed; every other byte of the
/// record stays as it is. Immutable: <see cref="With"/> and <see cref="WithName"/> return a new edit.
/// </summary>
public sealed class PlayerEdit
{
    private readonly Dictionary<string, int> _values;

    private PlayerEdit(Dictionary<string, int> values, string? name)
    {
        _values = values;
        Name = name;
    }

    /// <summary>Gets an edit that changes nothing.</summary>
    public static PlayerEdit Empty { get; } = new([], null);

    /// <summary>Gets the field ids and new values, in no particular order.</summary>
    public IReadOnlyDictionary<string, int> Values => _values;

    /// <summary>Gets the new name, or null when the name is not changed.</summary>
    public string? Name { get; }

    /// <summary>Gets a value indicating whether the edit changes nothing.</summary>
    public bool IsEmpty => _values.Count == 0 && Name is null;

    /// <summary>Returns an edit that also sets <paramref name="id"/> to <paramref name="value"/> (replacing an earlier value for it).</summary>
    /// <param name="id">A <see cref="PlayerField.Id"/>; an unknown id is rejected when the edit is applied, not here.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The new edit.</returns>
    public PlayerEdit With(string id, int value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        var copy = new Dictionary<string, int>(_values, StringComparer.OrdinalIgnoreCase) { [id] = value };
        return new(copy, Name);
    }

    /// <summary>Returns an edit that also renames the character.</summary>
    /// <param name="name">The new name; checked when the edit is applied.</param>
    /// <returns>The new edit.</returns>
    public PlayerEdit WithName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new(new Dictionary<string, int>(_values, StringComparer.OrdinalIgnoreCase), name);
    }
}
