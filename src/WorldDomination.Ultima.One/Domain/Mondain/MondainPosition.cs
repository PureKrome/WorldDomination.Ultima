namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>A zero-based arena cell.</summary>
public readonly record struct MondainPosition(int X, int Y)
{
    internal bool IsInside => X is >= 0 and < MondainArena.Width && Y is >= 0 and < MondainArena.Height;
    internal bool IsTraceInterior => IsInside && X > 0 && Y > 0;
    internal int Index => X * MondainArena.Height + Y;
    internal int DistanceTo(MondainPosition other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
}
