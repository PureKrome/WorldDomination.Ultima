namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>One game data file that is not ok, as reported by <c>--check</c>.</summary>
public sealed record GameCheckFile(string Name, GameFileState State, long Size, int MinimumSize);
