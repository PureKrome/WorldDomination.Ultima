namespace WorldDomination.Ultima.Two.DomainTests.Commands.OfferCommandTests;

internal static class OfferFixture
{
    internal const string Asking = "OFFER GOLD DIRECT-EAST\nHOW MUCH (*100) ? ";

    // A person east of the player in a town of era 3, with 0999 gold.
    internal static TalkFixture Town(byte objectByte)
    {
        var fixture = new TalkFixture(2, 20, 20);
        fixture.State.Era = 3;
        fixture.SetGold(0x09, 0x99);
        fixture.PersonEast(0x40, objectByte);
        return fixture;
    }

    internal static string Offer(TalkFixture fixture, char digit, params byte[] random)
    {
        var command = OfferCommand.Start(fixture.State, Direction.East, new FixedRandom(random));
        command.TakeText();
        command.Answer((byte)digit);
        return command.TakeText();
    }
}
