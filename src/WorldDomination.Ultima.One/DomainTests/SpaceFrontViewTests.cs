using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SpaceFrontViewTests
{
    [Fact]
    public void FinishFrontPoll_CenterSector_DispatchesAimSpeedFireAndRestoresMap()
    {
        var visit = Start();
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
        pixels[90 * 320 + 80].ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(19, true, true)]
    [InlineData(19, true, false)]
    [InlineData(20, false, false)]
    public void FinishFrontPoll_LiveHit_AwardsPersistentProgressAndPresentsOnlyTwentieth(int kills, bool ace, bool acknowledge)
    {
        var visit = Start(seed: 1865, kills: (short)kills);
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.EnterEncounter(1);
        FrontPoll(visit, (byte)'V');
        visit.IsFrontView.ShouldBeTrue();
        visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.EliminateFirstNext));
        visit.CopyPixels(pixels);
        pixels[74 * 320 + 157].ShouldBe((byte)3);

        var keys = new Queue<byte>([(byte)'F', (byte)'8']);
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(keys.Dequeue, keys.Clear);
        visit.Fuel.ShouldBe((short)311);
        visit.ShowingAce.ShouldBe(ace);
        visit.FrontPauseTicks.ShouldBe(ace ? 5 : 0);
        if (ace)
        {
            visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.Hit));

            // 21fc: a box over the cockpit, not a blank screen. The target inside it is cleared; the frame is not.
            visit.CopyPixels(pixels);
            pixels[74 * 320 + 157].ShouldBe((byte)0);
            pixels[26 * 320 + 100].ShouldNotBe((byte)0);
            pixels[60 * 320 + 9].ShouldNotBe((byte)0);
            visit.AcePanelText.ShouldBe(
            [
                (11, 6, SpaceFlightFixture.Text(SpaceTexts.AceAchieved)),
                (14, 8, SpaceFlightFixture.Text(SpaceTexts.AceRank)),
                (15, 10, SpaceFlightFixture.Text(SpaceTexts.AceTitle))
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
        for (int i = 0; i < 181 && visit.PendingReturn is null; i++)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        var returned = visit.PendingReturn.ShouldNotBeNull();
        Read(returned, 0x26).ShouldBe((short)6100);
        Read(returned, 0xa6).ShouldBe((short)(kills + 1));
        Read(returned, 0xb0).ShouldBe((short)311);
        Read(returned, 0x34).ShouldBe((short)39);
    }

    [Fact]
    public void FinishFrontPause_EnemyBeamHitsBeforeKeyboard_PreservesReserveOnFatalReturn()
    {
        const int attackPoll = 422;
        var visit = Start(shields: 321);
        visit.EnterEncounter(1);
        int keyReads = 0;
        for (int i = 1; i <= attackPoll; i++)
        {
            visit.BeginFrontPoll();
            visit.FinishFrontPoll(ReadKey, IgnoreFlush);
            if (i < attackPoll && visit.FrontPauseTicks > 0)
            {
                visit.FinishFrontPause(ReadKey, IgnoreFlush);
            }
        }

        visit.FrontPauseTicks.ShouldBe(2);
        keyReads.ShouldBe(attackPoll - 1);
        visit.Shields.ShouldBe((short)321);
        visit.FinishFrontPause(ReadKey, IgnoreFlush);
        keyReads.ShouldBe(attackPoll - 1);
        visit.Shields.ShouldBe((short)0);
        var returned = visit.PendingReturn.ShouldNotBeNull();
        Read(returned, 0x16).ShouldBe((short)0);
        Read(returned, 0x28).ShouldBe((short)0);
        Read(returned, 0xb2).ShouldBe((short)321);

        byte ReadKey()
        {
            keyReads++;
            return 0;
        }
    }

    [Fact]
    public void FinishFrontPoll_HitWithTwoEnemies_RemovesOnlyOneAndKeepsCombatActive()
    {
        var visit = Start(seed: 1865, kills: 0);
        visit.EnterEncounter(2);

        FrontPoll(visit, (byte)'F');
        FrontPoll(visit, (byte)'V');

        visit.IsFrontView.ShouldBeTrue();
        visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.EliminateFirstNext));
        visit.VesselsDestroyed.ShouldBe((short)1);
        visit.Experience.ShouldBe((short)6100);
        visit.Fuel.ShouldBe((short)311);
    }

    [Fact]
    public void FinishFrontPoll_InsufficientFuel_LeavesSpeedAndAimUnchanged()
    {
        var visit = Start(fuel: 1);
        var pixels = new byte[SpaceFlightSession.PixelCount];

        FrontPoll(visit, (byte)'2');
        FrontPoll(visit, 2);
        visit.BeginFrontPoll();
        visit.CopyPixels(pixels);

        visit.Fuel.ShouldBe((short)1);
        visit.Speed.ShouldBe(1);
        visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.NotEnoughFuel));
        pixels[79 * 320 + 159].ShouldBe((byte)3);
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, 3)]
    [InlineData(VideoAdapter.Ega, 15)]
    [InlineData(VideoAdapter.Tandy, 15)]
    public void DrawFighter_NonzeroPhaseAndFrame_OrDrawsThenClearsTheMask(VideoAdapter adapter, int white)
    {
        var scene = new SpaceFlightScene(SpaceFlightFixture.Assets(adapter));
        var pixels = new byte[SpaceFlightSession.PixelCount];
        scene.DrawFrontFrame();
        const int x = 103, y = 50, frame = 6;
        scene.DrawStar(x + frame + 1, y, visible: true);
        scene.DrawFighter(x, y, frame, visible: true);
        scene.DrawFighter(x, y, frame, visible: true);
        scene.CopyPixels(pixels);
        pixels[y * 320 + x + frame].ShouldBe((byte)white);
        pixels[y * 320 + x].ShouldBe((byte)0);
        scene.DrawFighter(x, y, frame, visible: false);
        scene.CopyPixels(pixels);
        pixels[y * 320 + x + frame].ShouldBe((byte)0);
        pixels[y * 320 + x + frame + 1].ShouldBe((byte)white);
    }

    [Fact]
    public void EnterEncounter_SeededDestination_MovesTheSpawnBeforeFirstDraw()
    {
        var visit = Start(seed: 1865);
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.EnterEncounter(1);
        visit.CopyPixels(pixels);
        pixels[75 * 320 + 158].ShouldBe((byte)0);
        visit.BeginFrontPoll();
        visit.CopyPixels(pixels);
        pixels[74 * 320 + 157].ShouldBe((byte)0);

        visit.FinishFrontPoll(() => 0, IgnoreFlush);

        // Spawned at (158,75) on entry, then moved away from (159,79) during the first poll.
        visit.CopyPixels(pixels);
        pixels[74 * 320 + 157].ShouldBe((byte)3);
        pixels[75 * 320 + 158].ShouldBe((byte)0);
    }

    [Fact]
    public void FinishFrontPoll_EmptyFirstHitInterval_RendersTargetButFireSpendsFuelAndMisses()
    {
        var visit = Start(seed: 1865, fuel: 10, emptyFirstHitInterval: true);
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
        visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.Fire));
    }

    [Theory]
    [InlineData(9, 9)]
    [InlineData(10, 0)]
    public void FinishFrontPoll_EmptySector_FireRequiresAndSpendsExactlyTenFuel(int initial, int remaining)
    {
        var visit = Start(fuel: (short)initial);
        FrontPoll(visit, (byte)'F');
        visit.Fuel.ShouldBe((short)remaining);
        visit.VesselsDestroyed.ShouldBe((short)19);
    }

    [Fact]
    public void FinishPoll_EmptyFuel_DoesNotChangeView()
    {
        var visit = Start(fuel: 0);
        visit.IsFrontView.ShouldBeFalse();
        visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.NotEnoughFuel));
    }

    private static void FrontPoll(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, IgnoreFlush);
    }

    private static void IgnoreFlush()
    {
    }

    private static SpaceFlightSession Start(
        short seed = 0,
        short kills = 19,
        short fuel = 321,
        short shields = 654,
        bool emptyFirstHitInterval = false)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x26, 6000);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x32, seed);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0xa6, kills);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        var departure = new OutSpaceDeparture(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes)));
        var visit = SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga, emptyFirstHitInterval: emptyFirstHitInterval),
            out _,
            new MidnightClock()).ShouldNotBeNull();
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        return visit;
    }

    private static short Read(OutTransfer transfer, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[offset..]);

    private sealed class MidnightClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
