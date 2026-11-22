namespace WorldDomination.Ultima.One.Domain.Out;

internal readonly record struct OutObject(byte Tile, (int X, int Y) Position, short HitPoints);
