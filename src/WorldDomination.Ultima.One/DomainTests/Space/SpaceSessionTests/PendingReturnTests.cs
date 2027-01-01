using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSessionFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class PendingReturnTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 654)]
    public void PendingReturn_GivenFatalShieldsOrTheWrongShip_ShouldZeroOnlyTheFatalFields(int ship, short shields)
    {
        // Arrange.
        byte[] original = Player(321, shields);
        var departure = Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure) { ShipType = ship };
        byte[] expected = (byte[])original.Clone();
        ZeroVitals(expected);
        Word(expected, 0xb0, 0);
        Word(expected, 0xb2, 0);

        // Act.
        session.ResolveEarthApproach(
            3,
            3,
            84,
            51,
            overlap: true);
        var firstReturn = session.PendingReturn;
        session.CheckShields();

        // Assert.
        AssertReturn(session, departure, expected);
        session.PendingReturn.ShouldBeSameAs(firstReturn);
        departure.Transfer.Record.Bytes.ToArray().ShouldBe(original);
    }
}
