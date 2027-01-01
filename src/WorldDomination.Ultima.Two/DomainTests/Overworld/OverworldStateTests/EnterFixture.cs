namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

internal static class EnterFixture
{
    internal static OverworldState StartOnTerrain(WorldFixture fixture, int viewValue, byte era = 2)
    {
        var bytes = fixture.AddMapSet(era, 0);
        bytes[(20 * 64) + 20] = (byte)(viewValue * 4);
        for (byte map = 1; map <= 5; map++)
        {
            fixture.AddMapSet(era, map);
        }

        return fixture.Start(era: era);
    }
}
