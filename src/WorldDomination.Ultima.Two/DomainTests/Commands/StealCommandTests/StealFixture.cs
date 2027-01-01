namespace WorldDomination.Ultima.Two.DomainTests.Commands.StealCommandTests;

internal static class StealFixture
{
    internal const string Echo = "STEAL DIRECT-EAST\n";

    // A shop east of the player: the counter at x + 1 and the shopkeeper behind it.
    internal static TalkFixture Shop(byte map, byte x, byte y)
    {
        var shop = new TalkFixture(map, x, y).WithShopEast();
        shop.Record[0x1d] = 0;
        return shop;
    }
}
