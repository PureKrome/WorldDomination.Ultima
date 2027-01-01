using WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSessionFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class ServiceAtStationTests
{
    [Fact]
    public void ServiceAtStation_GivenPoorArmor_ShouldPrintWelcomeAndVacuumLinesBeforeDying()
    {
        // Arrange.
        byte[] record = SpaceMessageFixture.Departure().Record;
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0x2e), 3);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(record))));

        // Act.
        bool serviced = session.ServiceAtStation();

        // Assert.
        serviced.ShouldBeFalse();
        session.Log.Lines.ShouldBe([SpaceTexts.Docked, SpaceTexts.VacuumFirst, SpaceTexts.VacuumNext, ""]);
        session.FatalReadout.ShouldNotBeNull();
    }

    [Theory]
    [InlineData(0, 1000, 1000)]
    [InlineData(1, 5000, 1000)]
    [InlineData(2, 2500, 5000)]
    public void ServiceAtStation_GivenPaymentWithSuitableArmor_ShouldRefillByType(int ship, short fuel, short shields)
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x24, 500);
        Word(original, 0x2e, 4);
        var departure = SpaceSessionFixture.Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure) { ShipType = ship };
        byte[] expected = (byte[])original.Clone();
        Word(expected, 0x24, 0);
        Word(expected, 0xb0, ship == 0 ? fuel : (short)0);
        Word(expected, 0xb2, ship == 0 ? shields : (short)0);
        if (ship != 0)
        {
            ZeroVitals(expected);
        }

        // Act.
        bool serviced = session.ServiceAtStation();
        bool servicedAgain = session.ServiceAtStation();
        var reserves = (session.Fuel, session.Shields);
        session.ResolveEarthApproach(
            3,
            3,
            60,
            75,
            overlap: true);

        // Assert.
        serviced.ShouldBeTrue();
        servicedAgain.ShouldBeFalse();
        reserves.ShouldBe((fuel, shields));
        AssertReturn(session, departure, expected);
    }

    [Theory]
    [InlineData(10500, 9999)]
    [InlineData(10499, 9999)]
    [InlineData(10498, 9998)]
    public void ServiceAtStation_GivenCoinsAboveTheCapAfterPayment_ShouldCapAtNineThousandNineHundredNinetyNine(
        short coins,
        short expectedCoins)
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x24, coins);
        Word(original, 0x2e, 4);
        var departure = SpaceSessionFixture.Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure);
        byte[] expected = (byte[])original.Clone();
        Word(expected, 0x24, expectedCoins);
        Word(expected, 0xb0, 1000);
        Word(expected, 0xb2, 1000);

        // Act.
        bool serviced = session.ServiceAtStation();
        session.ResolveEarthApproach(
            3,
            3,
            60,
            75,
            overlap: true);

        // Assert.
        serviced.ShouldBeTrue();
        AssertReturn(session, departure, expected);
    }

    [Fact]
    public void ServiceAtStation_GivenPoorArmorAndInsufficientCoins_ShouldKillBeforePaymentAndKeepTheReserve()
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x24, 499);
        Word(original, 0x2e, 3);
        var departure = SpaceSessionFixture.Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure);
        byte[] expected = (byte[])original.Clone();
        ZeroVitals(expected);

        // Act.
        bool serviced = session.ServiceAtStation();

        // Assert.
        serviced.ShouldBeFalse();
        AssertReturn(session, departure, expected);
    }
}
