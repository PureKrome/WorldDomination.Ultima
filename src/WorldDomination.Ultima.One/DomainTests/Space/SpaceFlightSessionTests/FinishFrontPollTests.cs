using WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceFrontViewFixture;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceSectorTravelFixture;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class FinishFrontPollTests
{
    [Fact]
    public void FinishFrontPoll_GivenTheCenterSector_ShouldDispatchAimSpeedFireAndRestoreTheMap()
    {
        var visit = SpaceFrontViewFixture.Start();
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.IsFrontView.ShouldBeTrue();
        visit.Speed.ShouldBe(1);
        visit.FrontRetraces.ShouldBe(8);

        FrontPoll(visit, (byte)'8');
        visit.Fuel.ShouldBe((short)293);
        visit.FrontRetraces.ShouldBe(1);

        FrontPoll(visit, 2);
        visit.Fuel.ShouldBe((short)291);
        visit.BeginFrontPoll();
        visit.CopyPixels(pixels);
        pixels[79 * 320 + 163].ShouldBe((byte)3);
        visit.FinishFrontPoll(() => (byte)'F', IgnoreFlush);
        visit.Fuel.ShouldBe((short)281);
        visit.VesselsDestroyed.ShouldBe((short)19);
        visit.Experience.ShouldBe((short)6000);

        FrontPoll(visit, (byte)' ');
        visit.CopyPixels(pixels);
        pixels[79 * 320 + 159].ShouldBe((byte)3);
        FrontPoll(visit, (byte)'v');
        visit.IsFrontView.ShouldBeFalse();
        visit.CopyPixels(pixels);
        pixels[90 * 320 + 75].ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(19, true, true)]
    [InlineData(19, true, false)]
    [InlineData(20, false, false)]
    public void FinishFrontPoll_GivenALiveHit_ShouldAwardPersistentProgressAndPresentOnlyTwentieth(int kills, bool ace, bool acknowledge)
    {
        var visit = SpaceFrontViewFixture.Start(seed: 1865, kills: (short)kills);
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.EnterEncounter(1, frame: 1);
        FrontPoll(visit, (byte)'V');
        visit.IsFrontView.ShouldBeTrue();
        visit.Message.ShouldBe(SpaceTexts.EliminateFirstNext);
        visit.CopyPixels(pixels);
        pixels[74 * 320 + 158].ShouldBe((byte)3);

        var keys = new Queue<byte>([(byte)'F', (byte)'8']);
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(keys.Dequeue, keys.Clear);
        visit.Fuel.ShouldBe((short)311);
        visit.ShowingAce.ShouldBe(ace);
        visit.FrontPauseTicks.ShouldBe(ace ? 5 : 0);
        if (ace)
        {
            visit.Message.ShouldBe(SpaceTexts.Hit);

            // 21fc: a box over the cockpit, not a blank screen. The target inside it is cleared; the frame is not.
            visit.CopyPixels(pixels);
            pixels[74 * 320 + 158].ShouldBe((byte)0);
            pixels[26 * 320 + 100].ShouldNotBe((byte)0);
            pixels[60 * 320 + 9].ShouldNotBe((byte)0);
            visit.AcePanelText.ShouldBe(
            [
                (11, 6, SpaceTexts.AceAchieved),
                (14, 8, SpaceTexts.AceRank),
                (15, 10, SpaceTexts.AceTitle)
            ]);
            keys.ShouldBeEmpty();
            keys.Enqueue((byte)'8');
            visit.FinishFrontPause(
                () => throw new InvalidOperationException("Ace does not read input during its timed pause."),
                keys.Clear);
            keys.ShouldBeEmpty();
            visit.AwaitingAceAcknowledgement.ShouldBeTrue();

            if (acknowledge)
            {
                keys.Enqueue((byte)'8');
                keys.Enqueue((byte)'F');
                visit.PollAceAcknowledgement(keys.Dequeue, keys.Clear);
                keys.ShouldBeEmpty();
            }
            else
            {
                for (int i = 0; i < 10_000; i++)
                {
                    visit.PollAceAcknowledgement(() => 0, keys.Clear);
                }

                visit.AwaitingAceAcknowledgement.ShouldBeTrue();
                visit.PollAceAcknowledgement(() => 0, keys.Clear);
            }

            visit.ShowingAce.ShouldBeFalse();
            visit.Speed.ShouldBe(1);
        }

        FrontPoll(visit, (byte)'V');
        visit.IsFrontView.ShouldBeFalse();
        for (int i = 0; i < 185 && visit.PendingReturn is null; i++)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        var returned = visit.PendingReturn.ShouldNotBeNull();
        SpaceFrontViewFixture.Read(returned, 0x26).ShouldBe((short)6100);
        SpaceFrontViewFixture.Read(returned, 0xa6).ShouldBe((short)(kills + 1));
        SpaceFrontViewFixture.Read(returned, 0xb0).ShouldBe((short)311);
        SpaceFrontViewFixture.Read(returned, 0x34).ShouldBe((short)39);
    }

    [Fact]
    public void FinishFrontPoll_GivenAHitWithTwoEnemies_ShouldRemoveOnlyOneAndKeepCombatActive()
    {
        var visit = SpaceFrontViewFixture.Start(seed: 1865, kills: 0);
        visit.EnterEncounter(2, frame: 1);

        FrontPoll(visit, (byte)'F');
        FrontPoll(visit, (byte)'V');

        visit.IsFrontView.ShouldBeTrue();
        visit.Message.ShouldBe(SpaceTexts.EliminateFirstNext);
        visit.VesselsDestroyed.ShouldBe((short)1);
        visit.Experience.ShouldBe((short)6100);
        visit.Fuel.ShouldBe((short)311);
    }

    [Fact]
    public void FinishFrontPoll_GivenInsufficientFuel_ShouldLeaveSpeedAndAimUnchanged()
    {
        var visit = SpaceFrontViewFixture.Start(fuel: 1);
        var pixels = new byte[SpaceFlightSession.PixelCount];

        FrontPoll(visit, (byte)'2');
        FrontPoll(visit, 2);
        visit.BeginFrontPoll();
        visit.CopyPixels(pixels);

        visit.Fuel.ShouldBe((short)1);
        visit.Speed.ShouldBe(1);
        visit.Message.ShouldBe(SpaceTexts.NotEnoughFuel);
        pixels[79 * 320 + 159].ShouldBe((byte)3);
    }

    [Fact]
    public void FinishFrontPoll_GivenAnEmptyFirstHitInterval_ShouldRenderTheTargetAndLetFireSpendFuelAndMiss()
    {
        var visit = SpaceFrontViewFixture.Start(seed: 1865, fuel: 10);
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.EnterEncounter(1);
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() =>
        {
            visit.CopyPixels(pixels);
            // Y delta is 5: swapping the original (5,4) interval would register this shot as a hit.
            pixels[74 * 320 + 157].ShouldBe((byte)3);
            return (byte)'F';
        }, IgnoreFlush);

        visit.Fuel.ShouldBe((short)0);
        visit.Experience.ShouldBe((short)6000);
        visit.VesselsDestroyed.ShouldBe((short)19);
        visit.ShowingAce.ShouldBeFalse();
        visit.Message.ShouldBe(SpaceTexts.Fire);
    }

    [Theory]
    [InlineData(9, 9)]
    [InlineData(10, 0)]
    public void FinishFrontPoll_GivenAnEmptySector_ShouldRequireAndSpendExactlyTenFuelToFire(int initial, int remaining)
    {
        var visit = SpaceFrontViewFixture.Start(fuel: (short)initial);
        FrontPoll(visit, (byte)'F');
        visit.Fuel.ShouldBe((short)remaining);
        visit.VesselsDestroyed.ShouldBe((short)19);
    }

    [Fact]
    public void FinishFrontPoll_GivenAJumpNeedsFrontViewAndHundredFuel_ShouldChargeOnlyAtCompletion()
    {
        // Arrange.
        var shortFuel = SpaceSectorTravelFixture.Start(99);
        var exactFuel = SpaceSectorTravelFixture.Start(100);
        SpaceFlightSessionFixture.Poll(exactFuel, (byte)'H');

        // Act.
        string mapRejection = exactFuel.Message;
        SpaceFlightSessionFixture.Poll(shortFuel, (byte)'V');
        PollFront(shortFuel, (byte)'H');
        SpaceFlightSessionFixture.Poll(exactFuel, (byte)'V');
        PollFront(exactFuel, (byte)'H');
        for (int i = 0; i < 164; i++)
        {
            exactFuel.BeginFrontPoll();
            exactFuel.FinishFrontPoll(UnexpectedKey, NoFlush);
            if (exactFuel.Warping)
            {
                exactFuel.AdvanceWarp(SpaceWarp.Total, NoFlush);
            }
        }

        var before = (exactFuel.Fuel, exactFuel.SectorPosition);
        int flushes = 0;
        exactFuel.BeginFrontPoll();
        exactFuel.FinishFrontPoll(UnexpectedKey, () => flushes++);

        // Assert.
        mapRejection.ShouldBe(SpaceTexts.HyperJumpFrontNext);
        shortFuel.Message.ShouldBe(SpaceTexts.NotEnoughFuel);
        shortFuel.SectorPosition.ShouldBe((3, 3));
        shortFuel.Fuel.ShouldBe((short)99);
        before.ShouldBe(((short)100, (3, 3)));
        flushes.ShouldBe(1);
        exactFuel.Fuel.ShouldBe((short)0);
        exactFuel.SectorPosition.ShouldBe((2, 3));
        exactFuel.Speed.ShouldBe(1);
    }

    [Fact]
    public void FinishFrontPoll_GivenASeededEncounterHyperjump_ShouldSpawnAfterTheFirstOrdinaryStarUpdate()
    {
        // Arrange.
        var visit = SpaceSectorTravelFixture.Start(1000, seed: 1);
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
        JumpWest(visit);

        // Act.
        var onArrival = visit.FighterPosition;
        visit.BeginFrontPoll();
        var beforeRetraces = visit.FighterPosition;
        visit.FinishFrontPoll(() => 0, NoFlush);
        var afterSpawn = visit.FighterPosition;
        PollFront(visit, 0);

        // Assert.
        onArrival.ShouldBe((0, 0));
        beforeRetraces.ShouldBe((0, 0));
        afterSpawn.ShouldBe((172, 71));
        visit.FighterPosition.ShouldBe((173, 70));
    }

    [Fact]
    public void FinishFrontPoll_GivenASeededEnemyAndAWestwardLoop_ShouldPersistTheKillAndReturnThroughEarth()
    {
        // Arrange.
        var visit = SpaceSectorTravelFixture.Start(1000, seed: 1);
        var west = visit.Grid[(2, 3)];
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
        JumpWest(visit);
        // A frame-6 fighter: the DOS frame-0 hit box is empty (top 5, bottom 4), so only grown frames can be hit.
        visit.EnterEncounter(west.Enemies, frame: 6);

        // Act.
        PollFront(visit, (byte)'F');
        int remaining = west.Enemies;
        for (int i = 0; i < 6; i++)
        {
            JumpWest(visit);
        }

        var home = visit.SectorPosition;
        PollFront(visit, (byte)'V');
        for (int i = 0; i < 185 && visit.PendingReturn is null; i++)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        // Assert.
        remaining.ShouldBe(1);
        west.Enemies.ShouldBe(1);
        west.Ships.ShouldAllBe(ship => ship == null);
        home.ShouldBe((3, 3));
        var transfer = visit.PendingReturn.ShouldNotBeNull();
        SpaceSectorTravelFixture.Read(transfer, 0x26).ShouldBe((short)7000);
        SpaceSectorTravelFixture.Read(transfer, 0xa6).ShouldBe((short)21);
        SpaceSectorTravelFixture.Read(transfer, 0xb0).ShouldBe((short)290);
        SpaceSectorTravelFixture.Read(transfer, 0xb2).ShouldBe((short)654);
        SpaceSectorTravelFixture.Read(transfer, 0x34).ShouldBe((short)39);
    }

    [Fact]
    public void FinishFrontPoll_GivenAStarPassThenAShot_ShouldRequestTwoTicksThenTheBeam()
    {
        // Arrange.
        var visit = SpaceSoundFixture.Start(sound: 1);
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
        visit.TakeSounds();

        // Act.
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => (byte)'F', () => { });

        // Assert.
        visit.TakeSounds().ShouldBe([Star, Star, Beam]);
    }

    [Fact]
    public void FinishFrontPoll_GivenAShotWithoutFuel_ShouldRequestNoBeam()
    {
        // Arrange.
        var visit = SpaceSoundFixture.Start(sound: 1, fuel: 9);
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
        visit.TakeSounds();

        // Act.
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => (byte)'F', () => { });

        // Assert.
        visit.TakeSounds().ShouldBe([Star, Star]);
    }

    [Fact]
    public void FinishFrontPoll_GivenAnEnemyAttack_ShouldRequestTheBeamWhenFiredAndHitWhenItLands()
    {
        // Arrange.
        const int attackPoll = 422;
        var visit = SpaceSoundFixture.Start(sound: 1, shields: 321);
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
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
}
