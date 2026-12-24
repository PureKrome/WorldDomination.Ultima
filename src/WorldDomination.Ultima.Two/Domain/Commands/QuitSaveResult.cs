using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>The result of <see cref="QuitSaveCommand"/>; <see cref="Fault"/> is set when a file could not be written.</summary>
public sealed record QuitSaveResult(string Text, CommandEnd End, OverworldFault? Fault = null) : CommandResult(Text, End);
