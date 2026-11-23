using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SpaceSessionTests
{
    private static SpaceHitBox Target => new(3, 5, 21, 17);

    [Theory]
    [InlineData(false, 10, 3, (int)SpaceShot.Blocked, 10)]
    [InlineData(true, 9, 3, (int)SpaceShot.Blocked, 9)]
    [InlineData(true, 10, 2, (int)SpaceShot.Missed, 0)]
    [InlineData(true, 10, 22, (int)SpaceShot.Missed, 0)]
    public void Fire_BlockedOrMissed_DoesNotAdvanceProgression(
        bool frontView,
        short fuel,
        short aimX,
        int expected,
        short remaining)
    {
        // Arrange.
        var record = Player(fuel, 654);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(record)) { FrontView = frontView, Enemies = 2 };

        // Act.
        var shot = session.Fire(aimX, 5, Target);

        // Assert.
        shot.ShouldBe((SpaceShot)expected);
        session.Fuel.ShouldBe(remaining);
        session.Enemies.ShouldBe(2);
        session.Experience.ShouldBe((short)6000);
        session.Kills.ShouldBe((short)19);
    }

    [Theory]
    [InlineData(6000, 19, (int)SpaceShot.Ace, 6100)]
    [InlineData(9950, 20, (int)SpaceShot.Hit, 9999)]
    public void Fire_OnInclusiveFrameEdge_PersistsAwardThroughLanding(
        short experience,
        short kills,
        int expectedShot,
        short expectedExperience)
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x26, experience);
        Word(original, 0xa6, kills);
        var departure = Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure) { FrontView = true, Enemies = 2 };
        byte[] expected = (byte[])original.Clone();
        Word(expected, 0x26, expectedExperience);
        Word(expected, 0xa6, (short)(kills + 1));
        Word(expected, 0xb0, 311);

        // Act.
        var shot = session.Fire(21, 17, Target);
        session.FrontView = false;
        session.ResolveEarthApproach(
            3,
            3,
            60,
            75,
            overlap: true);

        // Assert.
        shot.ShouldBe((SpaceShot)expectedShot);
        session.Enemies.ShouldBe(1);
        AssertReturn(session, departure, expected);
        departure.Transfer.Record.Bytes.ToArray().ShouldBe(original);
    }

    [Fact]
    public void SetSpeed_FrontView_ChargesFourFuelPerAbsoluteStep()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(Player(20, 654)));

        // Act.
        bool rear = session.SetSpeed(2);
        session.FrontView = true;
        bool invalid = session.SetSpeed(9);
        bool slower = session.SetSpeed(2);
        bool tooExpensive = session.SetSpeed(6);
        bool faster = session.SetSpeed(4);

        // Assert.
        rear.ShouldBeFalse();
        invalid.ShouldBeFalse();
        faster.ShouldBeTrue();
        tooExpensive.ShouldBeFalse();
        slower.ShouldBeTrue();
        session.Speed.ShouldBe(4);
        session.Fuel.ShouldBe((short)0);
    }

    [Fact]
    public void SteerFlight_LessFuelThanThrustCost_TakesRemainingFuelButStillCoasts()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(Player(3, 654)));

        // Act.
        bool thrust = session.SteerFlight(3, atBerth: false);
        session.Flight.Advance();
        bool rotation = session.SteerFlight(2, atBerth: false);
        session.Flight.Advance();

        // Assert.
        thrust.ShouldBeTrue();
        rotation.ShouldBeFalse();
        session.Fuel.ShouldBe((short)0);
        (session.Flight.X, session.Flight.Y).ShouldBe((258, 90));
        session.Flight.ExhaustPolls.ShouldBe(8);
    }

    [Fact]
    public void SteerFlight_ThrustWhileBerthed_LosesShieldsBeforeFuel()
    {
        // Arrange.
        byte[] original = Player(321, 6);
        var departure = Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure);
        byte[] expected = (byte[])original.Clone();
        ZeroVitals(expected);

        // Act.
        bool thrust = session.SteerFlight(3, atBerth: true);

        // Assert.
        thrust.ShouldBeFalse();
        session.Shields.ShouldBe((short)0);
        session.Fuel.ShouldBe((short)321);
        AssertReturn(session, departure, expected);
    }

    [Fact]
    public void ResolveEarthApproach_CoastingIntoPackedOverlap_ReturnsRemainingReserves()
    {
        // Arrange.
        // The single background bit and sprite bit are synthetic, not the DOS art.
        const int stride = 80, earthPixelByte = 15, earthPixelRow = 90;
        byte[] original = Player(321, 654);
        var departure = Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure);
        var bank = new byte[7296];
        bank[2 * 152] = 0x08; // Left-facing shuttle's phase at x=62.
        var surface = new byte[stride * 200];
        surface[earthPixelRow * stride + earthPixelByte] = 0x08;
        byte[] expected = (byte[])original.Clone();
        Word(expected, 0xb0, 276);

        // Act.
        for (int poll = 0; poll < 27; poll++)
        {
            session.Flight.Advance();
            if (poll < 9)
            {
                _ = session.SteerFlight(3, atBerth: false);
            }
        }

        var position = (session.Flight.X, session.Flight.Y);
        bool overlap = SpacePackedBlitter.Draw(
            VideoAdapter.Cga,
            bank,
            surface,
            session.ShipType,
            session.Flight.Heading,
            position);
        session.ResolveEarthApproach(
            3,
            3,
            position.X,
            position.Y,
            overlap);

        // Assert.
        position.ShouldBe((62, 90));
        overlap.ShouldBeTrue();
        AssertReturn(session, departure, expected);
    }

    [Theory]
    [InlineData(2, 3, 60, 75, true, false)]
    [InlineData(3, 2, 60, 75, true, false)]
    [InlineData(3, 3, 35, 75, true, false)]
    [InlineData(3, 3, 85, 75, true, false)]
    [InlineData(3, 3, 60, 50, true, false)]
    [InlineData(3, 3, 60, 100, true, false)]
    [InlineData(3, 3, 60, 75, false, false)]
    [InlineData(3, 3, 60, 75, true, true)]
    public void ResolveEarthApproach_MissingRequirement_DoesNotReturn(
        int sectorX,
        int sectorY,
        int localX,
        int localY,
        bool overlap,
        bool frontView)
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(Player(321, 654))) { FrontView = frontView };

        // Act.
        session.ResolveEarthApproach(
            sectorX,
            sectorY,
            localX,
            localY,
            overlap);

        // Assert.
        session.PendingReturn.ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 654)]
    public void PendingReturn_FatalShieldsOrWrongShip_ZerosOnlyFatalFields(int ship, short shields)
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

    [Theory]
    [InlineData(0, 1000, 1000)]
    [InlineData(1, 5000, 1000)]
    [InlineData(2, 2500, 5000)]
    public void ServiceAtStation_PaidWithSuitableArmor_RefillsByType(int ship, short fuel, short shields)
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x24, 500);
        Word(original, 0x2e, 4);
        var departure = Departure(original);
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
    public void ServiceAtStation_CoinsAboveCapAfterPayment_CapsAtNineThousandNineHundredNinetyNine(
        short coins,
        short expectedCoins)
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x24, coins);
        Word(original, 0x2e, 4);
        var departure = Departure(original);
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
    public void ServiceAtStation_PoorArmorAndInsufficientCoins_KillsBeforePaymentAndKeepsReserve()
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x24, 499);
        Word(original, 0x2e, 3);
        var departure = Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure);
        byte[] expected = (byte[])original.Clone();
        ZeroVitals(expected);

        // Act.
        bool serviced = session.ServiceAtStation();

        // Assert.
        serviced.ShouldBeFalse();
        AssertReturn(session, departure, expected);
    }

    private static byte[] Player(short fuel, short shields)
    {
        var bytes = new byte[PlayerRecord.Size];
        Array.Fill(bytes, (byte)0x5a);
        Word(bytes, 0x26, 6000);
        Word(bytes, 0xa6, 19);
        Word(bytes, 0xb0, fuel);
        Word(bytes, 0xb2, shields);
        return bytes;
    }

    private static OutSpaceDeparture Departure(byte[] bytes) =>
        new(new OutTransfer(new OutHandoff(VideoAdapter.Tandy, 4), new PlayerRecord(bytes)));

    private static void AssertReturn(
        SpaceSession session,
        OutSpaceDeparture departure,
        byte[] expected)
    {
        var returned = session.PendingReturn.ShouldNotBeNull();
        returned.Handoff.ShouldBe(departure.Transfer.Handoff);
        returned.Record.Bytes.ToArray().ShouldBe(expected);
    }

    private static void ZeroVitals(byte[] record)
    {
        Word(record, 0x16, 0);
        Word(record, 0x28, 0);
    }

    private static void Word(byte[] bytes, int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), value);
}
