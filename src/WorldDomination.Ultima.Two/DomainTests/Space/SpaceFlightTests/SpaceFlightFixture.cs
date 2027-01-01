namespace WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests;

internal static class SpaceFlightFixture
{
    // 128 frames of mode 0, 128 of mode 1, then modes 2, 4 ... 0x7e (63 frames): the hyperwarp-in (6dfd).
    internal const int EngageFrames = 128 + 128 + 63;
}
