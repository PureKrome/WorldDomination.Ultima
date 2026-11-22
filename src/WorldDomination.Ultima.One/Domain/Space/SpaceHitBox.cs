namespace WorldDomination.Ultima.One.Domain.Space;

// Frame-relative, signed inclusive bounds used by SPACE 2326–234c.
internal readonly record struct SpaceHitBox(short Left, short Top, short Right, short Bottom)
{
    internal bool Contains(short x, short y) => x >= Left && x <= Right && y >= Top && y <= Bottom;
}
