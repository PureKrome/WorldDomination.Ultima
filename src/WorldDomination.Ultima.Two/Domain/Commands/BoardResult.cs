namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>What <c>B</c>oard did.</summary>
/// <param name="Text">What the handler printed.</param>
/// <param name="End">How the handler left.</param>
/// <param name="Vehicle">The vehicle the avatar boarded, or null when it did not.</param>
public sealed record BoardResult(string Text, CommandEnd End, BoardedVehicle? Vehicle) : CommandResult(Text, End);
