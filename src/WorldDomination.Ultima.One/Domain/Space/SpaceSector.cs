namespace WorldDomination.Ultima.One.Domain.Space;

internal sealed class SpaceSector((int X, int Y) hazard, (int X, int Y) station)
{
    internal (int X, int Y) Hazard { get; } = hazard;
    internal (int X, int Y) Station { get; } = station;
    internal int Enemies { get; set; }
    internal SpaceStationShip?[] Ships { get; } = new SpaceStationShip?[4];

    // 063a, 07e2, 0838: the berth offset depends on the ship type, not the slot.
    internal SpaceBerth Berth(SpaceAssets assets, int type, int index)
    {
        int offset = (index * 3 + type) * sizeof(short);
        return new(
            Station.X + assets.ReadWord(0xaee + offset),
            Station.Y + assets.ReadWord(0xb06 + offset),
            (SpaceHeading)(index ^ 1));
    }

    internal void Park(SpaceAssets assets, int slot, int type, int berth)
    {
        var (fuel, shields) = SpaceSession.Capacity(type);
        Ships[slot] = new(type, Berth(assets, type, berth), fuel, shields);
    }
}
