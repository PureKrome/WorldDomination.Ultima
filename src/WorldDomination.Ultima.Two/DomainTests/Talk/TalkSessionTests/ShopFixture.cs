namespace WorldDomination.Ultima.Two.DomainTests.Talk.TalkSessionTests;

internal static class ShopFixture
{
    internal const byte Town = 2;

    internal const byte Village = 1;

    internal static TalkFixture Shop(byte map, byte x, byte y)
    {
        var fixture = new TalkFixture(map, x, y).WithShopEast();
        fixture.SetAttributes(0x20, 0x20);
        fixture.SetGold(0x09, 0x99);
        return fixture;
    }
}
