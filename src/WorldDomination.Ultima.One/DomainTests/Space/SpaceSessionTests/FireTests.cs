using WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSessionFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class FireTests
{
    [Theory]
    [InlineData(19, (int)SpaceShot.Ace, false)]
    [InlineData(20, (int)SpaceShot.Hit, true)]
    [InlineData(25, (int)SpaceShot.Hit, true)]
    public void Fire_GivenAHit_ShouldPrintHitAndStillAceOnlyAboveTwentyKills(int kills, int expected, bool stillAce)
    {
        // Arrange.
        byte[] record = SpaceMessageFixture.Departure().Record;
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0xa6), (short)kills);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(record))))
        {
            FrontView = true,
            Enemies = 2
        };

        // Act.
        var shot = session.Fire(5, 5, new(3, 5, 21, 17));

        // Assert.
        shot.ShouldBe((SpaceShot)expected);
        session.Log.Lines.Contains(SpaceTexts.Hit).ShouldBeTrue();
        session.Log.Lines.Contains(SpaceTexts.StillAce).ShouldBe(stillAce);
    }

    [Theory]
    [InlineData(false, 10, 3, (int)SpaceShot.Blocked, 10)]
    [InlineData(true, 9, 3, (int)SpaceShot.Blocked, 9)]
    [InlineData(true, 10, 2, (int)SpaceShot.Missed, 0)]
    [InlineData(true, 10, 22, (int)SpaceShot.Missed, 0)]
    public void Fire_GivenABlockedOrMissedShot_ShouldNotAdvanceProgression(
        bool frontView,
        short fuel,
        short aimX,
        int expected,
        short remaining)
    {
        // Arrange.
        var record = Player(fuel, 654);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), SpaceSessionFixture.Departure(record)) { FrontView = frontView, Enemies = 2 };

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
    public void Fire_GivenAShotOnTheInclusiveFrameEdge_ShouldPersistTheAwardThroughLanding(
        short experience,
        short kills,
        int expectedShot,
        short expectedExperience)
    {
        // Arrange.
        byte[] original = Player(321, 654);
        Word(original, 0x26, experience);
        Word(original, 0xa6, kills);
        var departure = SpaceSessionFixture.Departure(original);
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
}
