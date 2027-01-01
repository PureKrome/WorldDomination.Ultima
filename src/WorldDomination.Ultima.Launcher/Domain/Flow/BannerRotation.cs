namespace WorldDomination.Ultima.Launcher.Domain.Flow;

/// <summary>Which game's banner the launcher shows: it cycles through the games that have one, in catalog order.</summary>
public sealed class BannerRotation
{
    /// <summary>How long each banner stays before the next one fades in.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(6);

    private readonly IReadOnlyList<string> _gameIds;
    private int _index;

    /// <param name="gameIds">The ids of the games that have a banner, in display order.</param>
    public BannerRotation(IReadOnlyList<string> gameIds)
    {
        ArgumentNullException.ThrowIfNull(gameIds);
        _gameIds = gameIds;
    }

    /// <summary>Gets the id of the game whose banner is showing, or null when no game has one.</summary>
    public string? Current => _gameIds.Count == 0 ? null : _gameIds[_index];

    /// <summary>Gets a value indicating whether there is more than one banner to cycle through.</summary>
    public bool Rotates => _gameIds.Count > 1;

    /// <summary>Gets a value indicating whether the rotation is paused: <see cref="Tick"/> then keeps the current banner.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>Pauses the rotation when it is running, resumes it when it is paused.</summary>
    /// <returns>True when the rotation is now paused.</returns>
    public bool TogglePause() => IsPaused = !IsPaused;

    /// <summary>The timer step: moves to the next banner unless the rotation is paused.</summary>
    /// <returns>The id of the game whose banner shows, or null when no game has one.</returns>
    public string? Tick() => IsPaused ? Current : Advance();

    /// <summary>Moves to the next banner, wrapping after the last.</summary>
    /// <returns>The id of the game whose banner now shows, or null when no game has one.</returns>
    public string? Advance()
    {
        if (_gameIds.Count != 0)
        {
            _index = (_index + 1) % _gameIds.Count;
        }

        return Current;
    }
}
