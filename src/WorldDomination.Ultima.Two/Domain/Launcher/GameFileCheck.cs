namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>One inspected file: its name, the smallest size the game reads, and what was found.</summary>
public sealed record GameFileCheck(string Name, int MinimumSize, GameFileState State, long ActualSize);
