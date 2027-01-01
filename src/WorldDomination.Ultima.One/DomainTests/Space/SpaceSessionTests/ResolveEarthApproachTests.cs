using WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSessionFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class ResolveEarthApproachTests
{
    [Theory]
    [InlineData(0, SpaceTexts.LandedSafely, "")]
    [InlineData(2, SpaceTexts.ShuttlesOnly, SpaceTexts.ShuttlesOnlyNext)]
    public void ResolveEarthApproach_GivenTheApproach_ShouldPrintTheLandingOrHeatShieldText(int ship, string first, string second)
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), SpaceMessageFixture.Departure().Departure) { ShipType = ship };

        // Act.
        session.ResolveEarthApproach(3, 3, 84, 51, overlap: true);

        // Assert.
        if (second.Length == 0)
        {
            session.Log.Lines.ShouldBe(["", "", first, ""]);
        }
        else
        {
            session.Log.Lines.ShouldBe(["", first, second, ""]);
        }
    }

    [Fact]
    public void ResolveEarthApproach_GivenCoastingIntoAPackedOverlap_ShouldReturnTheRemainingReserves()
    {
        // Arrange.
        // The single background bit and sprite bit are synthetic, not the DOS art.
        const int stride = 80, earthPixelByte = 15, earthPixelRow = 90;
        byte[] original = Player(321, 654);
        var departure = SpaceSessionFixture.Departure(original);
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
    public void ResolveEarthApproach_GivenAMissingRequirement_ShouldNotReturn(
        int sectorX,
        int sectorY,
        int localX,
        int localY,
        bool overlap,
        bool frontView)
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), SpaceSessionFixture.Departure(Player(321, 654))) { FrontView = frontView };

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
}
