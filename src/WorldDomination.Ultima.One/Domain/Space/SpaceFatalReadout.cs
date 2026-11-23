namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>HP and food as printed in the Shld and Fuel slots when SPACE returns to OUT fatally (0f25).</summary>
/// <param name="Shield">HP in the shield slot (62d8, at column 36, row 21).</param>
/// <param name="Fuel">Food in the fuel slot (6343, at column 36, row 22).</param>
public readonly record struct SpaceFatalReadout(SpaceReadout Shield, SpaceReadout Fuel);
