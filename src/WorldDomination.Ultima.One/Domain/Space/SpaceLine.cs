namespace WorldDomination.Ultima.One.Domain.Space;

internal static class SpaceLine
{
    // 585b via 583a: step on the major axis; an exact error tie takes the diagonal. Both end points are drawn.
    internal static IEnumerable<(int X, int Y)> Points((int X, int Y) start, (int X, int Y) end)
    {
        var (x, y) = start;
        int dx = Math.Abs(end.X - x), dy = Math.Abs(end.Y - y);
        int sx = Math.Sign(end.X - x), sy = Math.Sign(end.Y - y);
        bool horizontal = dx >= dy;
        int major = Math.Max(dx, dy), minor = Math.Min(dx, dy);
        int error = 2 * minor - major;
        for (int i = 0; i <= major; i++)
        {
            yield return (x, y);
            bool diagonal = error >= 0;
            x += horizontal || diagonal ? sx : 0;
            y += !horizontal || diagonal ? sy : 0;
            error += 2 * (diagonal ? minor - major : minor);
        }
    }
}
