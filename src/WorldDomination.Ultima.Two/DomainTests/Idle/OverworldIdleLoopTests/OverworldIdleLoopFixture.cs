namespace WorldDomination.Ultima.Two.DomainTests.Idle.OverworldIdleLoopTests;

internal static class OverworldIdleLoopFixture
{
    internal const double Polls = 10_240;

    internal const double DryRedraw = 24_508;

    internal const double SeaRedraw = 97_342;

    internal static (OverworldIdleLoop Loop, MapViewCells Cells, TileAnimation Animation, OverworldState World) AtSea() => On(0);

    internal static (OverworldIdleLoop Loop, MapViewCells Cells, TileAnimation Animation, OverworldState World) OnLand() => On(0x08);

    internal static (OverworldIdleLoop Loop, MapViewCells Cells, TileAnimation Animation, OverworldState World) On(byte tile)
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0, tile);
        var animation = new TileAnimation();
        var cells = new MapViewCells();
        return (new OverworldIdleLoop(cells, animation), cells, animation, fixture.Start());
    }
}
