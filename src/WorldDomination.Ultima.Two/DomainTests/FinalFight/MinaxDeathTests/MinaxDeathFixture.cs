namespace WorldDomination.Ultima.Two.DomainTests.FinalFight.MinaxDeathTests;

internal static class MinaxDeathFixture
{
    internal static SpaceFixture WithEndingMap(byte fill = 0x10)
    {
        var fixture = new SpaceFixture();
        fixture.World.AddMap("MAPX30", fill);
        return fixture;
    }
}
