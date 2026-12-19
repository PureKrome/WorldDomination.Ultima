namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The state of one required game data file in the game directory.</summary>
public enum GameFileState
{
    Ok,
    Missing,
    TooShort
}
