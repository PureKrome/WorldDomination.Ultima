namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>Whether <c>V</c>iew showed the map.</summary>
/// <param name="Text">What the handler printed.</param>
/// <param name="End">How the handler left.</param>
/// <param name="Viewed">True when a helm was used and the map view (<c>29d2</c>) is shown; the host draws it and waits for a key.</param>
public sealed record ViewResult(string Text, CommandEnd End, bool Viewed) : CommandResult(Text, End);
