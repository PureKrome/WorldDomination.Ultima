namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE 063a / 07e2 / 0838: position depends on both the berth and the ship type.
internal readonly record struct SpaceBerth(int X, int Y, SpaceHeading Heading);
