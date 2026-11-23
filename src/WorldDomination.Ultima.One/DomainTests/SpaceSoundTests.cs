using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Sound;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SpaceSoundTests
{
    private const int Crunch = 0, Error = 1, Hit = 2, Beam = 8, Star = 9;

    // The effect routines at 5d43-5e15, decoded from the EXE bytes, give these loop totals through the shared table.
    [Fact]
    public void Pulses_SoundsSpaceRequests_MatchTheDecodedSpaceRoutines()
    {
        // Arrange.
        int sweep200 = Enumerable.Range(1, 200).Sum(step => Loops8((byte)(0x7e + 5 * step)));
        int fall = Enumerable.Range(1, 0xfb).Sum(bl => 256 - bl);

        // Act.
        int[] totals = [.. new[] { Crunch, Error, Hit, Beam, Star }.Select(id => OutSounds.Pulses(id).Sum(p => p.Loops))];

        // Assert.
        totals.ShouldBe([16 * 1000, 48 * 0x163, sweep200, fall, 5 + 10 + 15 + 20]);
    }

    [Fact]
    public void TakeSounds_Collision_RequestsCrunchOnlyWhileSoundFlagIsOn()
    {
        // Arrange.
        var on = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));
        var off = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 0));

        // Act.
        on.ResolveCollision((0, 0));
        off.ResolveCollision((0, 0));

        // Assert.
        on.TakeSounds().ShouldBe([Crunch]);
        on.TakeSounds().ShouldBeEmpty();
        off.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void TakeSounds_ToggledNoise_FollowsTheRecordFlag()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));

        // Act.
        session.ToggleSound();
        session.ResolveCollision((0, 0));
        session.ToggleSound();
        session.ResolveCollision((0, 0));

        // Assert.
        session.TakeSounds().ShouldBe([Crunch]);
    }

    [Fact]
    public void TakeSounds_ShotThatHits_RequestsHitBeforeTheMessage()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1)) { FrontView = true, Enemies = 2 };

        // Act.
        _ = session.Fire(5, 5, new SpaceHitBox(3, 5, 21, 17));

        // Assert.
        session.TakeSounds().ShouldBe([Hit]);
    }

    [Fact]
    public void TakeSounds_EnemyHit_RequestsHit()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));

        // Act.
        session.TakeEnemyHit();

        // Assert.
        session.TakeSounds().ShouldBe([Hit]);
    }

    [Fact]
    public void TakeSounds_SteeringIntoBerth_RequestsCrunch()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));

        // Act.
        _ = session.SteerFlight(3, atBerth: true);

        // Assert.
        session.TakeSounds().ShouldBe([Crunch]);
    }

    [Theory]
    [InlineData('A', 1)]
    [InlineData('Z', 0)]
    [InlineData('F', 1)]
    [InlineData('?', 1)]
    public void Poll_RefusedOrUnknownKey_RequestsTheErrorBeepWhenSoundIsOn(char key, int expectedBeeps)
    {
        // Arrange.
        var visit = Start(sound: 1);
        visit.TakeSounds();

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)key);

        // Assert.
        visit.TakeSounds().ShouldBe(Enumerable.Repeat(Error, expectedBeeps));
    }

    [Fact]
    public void Poll_RefusedKeyWithSoundOff_RequestsNothing()
    {
        // Arrange.
        var visit = Start(sound: 0);

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)'A');

        // Assert.
        visit.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void FrontPoll_StarPassThenShot_RequestsTwoTicksThenTheBeam()
    {
        // Arrange.
        var visit = Start(sound: 1);
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        visit.TakeSounds();

        // Act.
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => (byte)'F', () => { });

        // Assert.
        visit.TakeSounds().ShouldBe([Star, Star, Beam]);
    }

    [Fact]
    public void FrontPoll_ShotWithoutFuel_RequestsNoBeam()
    {
        // Arrange.
        var visit = Start(sound: 1, fuel: 9);
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        visit.TakeSounds();

        // Act.
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => (byte)'F', () => { });

        // Assert.
        visit.TakeSounds().ShouldBe([Star, Star]);
    }

    [Fact]
    public void FrontPoll_EnemyAttack_RequestsBeamWhenFiredAndHitWhenItLands()
    {
        // Arrange.
        const int attackPoll = 422;
        var visit = Start(sound: 1, shields: 321);
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        visit.EnterEncounter(1);
        for (int i = 1; i < attackPoll; i++)
        {
            visit.BeginFrontPoll();
            visit.FinishFrontPoll(() => 0, () => { });
            if (visit.FrontPauseTicks > 0)
            {
                visit.FinishFrontPause(() => 0, () => { });
            }
        }

        visit.TakeSounds();

        // Act.
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => 0, () => { });
        var fired = visit.TakeSounds();
        visit.FinishFrontPause(() => 0, () => { });
        var landed = visit.TakeSounds();

        // Assert.
        fired.ShouldBe([Star, Star, Beam]);
        landed.ShouldBe([Hit]);
    }

    private static SpaceFlightSession Start(short sound, short fuel = 321, short shields = 654) =>
        SpaceFlightSession.Start(
            Departure(sound, fuel, shields),
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga),
            out _,
            new MidnightClock()).ShouldNotBeNull();

    private static OutSpaceDeparture Departure(short sound, short fuel = 321, short shields = 654)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x26, 6000);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0x38, sound);
        SpaceFlightFixture.Word(bytes, 0xa6, 19);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        return new(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes)));
    }

    private static int Loops8(byte register) => register == 0 ? 256 : register;

    private sealed class MidnightClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
