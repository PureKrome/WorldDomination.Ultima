namespace WorldDomination.Ultima.Two.PresentationTests.Timing.CommandTimingTests;

internal static class CommandTimingFixture
{
    internal static GameSpeed Slowest()
    {
        var speed = new GameSpeed();
        speed.Reset();
        while (speed.Slower())
        {
        }

        return speed;
    }
}
