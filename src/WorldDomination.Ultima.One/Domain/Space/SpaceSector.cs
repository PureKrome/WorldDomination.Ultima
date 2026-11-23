namespace WorldDomination.Ultima.One.Domain.Space;

internal sealed class SpaceSector((int X, int Y) hazard, (int X, int Y) station)
{
    internal (int X, int Y) Hazard { get; } = hazard;
    internal (int X, int Y) Station { get; } = station;
    internal int Enemies { get; set; }
    internal SpaceStationShip?[] Ships { get; } = new SpaceStationShip?[4];

    // 063a, 07e2, 0838: the berth offset depends on the ship type, not the slot.
    internal SpaceBerth Berth(int type, int index)
    {
        var (x, y) = SpaceData.BerthOffset(type, index);
        return new(
            Station.X + x,
            Station.Y + y,
            (SpaceHeading)(index ^ 1));
    }

    internal void Park(int slot, int type, int berth)
    {
        var (fuel, shields) = SpaceSession.Capacity(type);
        Ships[slot] = new(type, Berth(type, berth), fuel, shields);
    }
}
