namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The game folder for this run and where it came from.</summary>
public sealed record ResolvedGameDirectory(string Directory, GameDirectorySource Source);
