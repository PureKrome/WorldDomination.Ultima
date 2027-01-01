namespace WorldDomination.Ultima.Two.DomainTests.Space.LandingWalkTests;

internal static class LandingWalkFixture
{
    internal static (SpaceFixture Fixture, LandingWalk Walk) LandOnPlanet(byte destination, byte fill = 0x08)
    {
        var fixture = new SpaceFixture();
        fixture.AddPlanet(destination, fill);
        fixture.State.Destination = destination;
        fixture.State.Family = MapFileFamily.Planet;
        fixture.State.Era = destination;
        fixture.State.MapNumber = 0;
        LandingWalk.Begin(fixture.State, out var walk).ShouldBeNull();
        return (fixture, walk!);
    }
}
