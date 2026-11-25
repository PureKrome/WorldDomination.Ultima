using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SpaceWarpTests
{
    [Fact]
    public void StepDurations_SteamDosboxCycles_AreTheCountedInstructionsAtTwoMicrosecondsEach()
    {
        // Arrange and act.
        var trail = SpaceWarp.TrailStep;
        var erase = SpaceWarp.EraseStep;

        // Assert: (40 * 121 + 600 + 40) and (40 * 199 + 600 + 40) instructions at 500,000 per second.
        trail.ShouldBe(TimeSpan.FromSeconds(5_480 / 500_000.0));
        erase.ShouldBe(TimeSpan.FromSeconds(8_600 / 500_000.0));
        SpaceWarp.Total.ShouldBe(trail * 201 + erase * 200);
    }

    [Fact]
    public void AdvanceWarp_FirstPass_LeavesAGrowingTrailForEveryStar()
    {
        // Arrange.
        var visit = StartWarp();
        int before = ViewportPixels(visit);

        // Act.
        visit.AdvanceWarp(SpaceWarp.TrailStep * 5, NoFlush);
        int early = ViewportPixels(visit);
        visit.AdvanceWarp(SpaceWarp.TrailStep * 196, NoFlush);
        int afterPassOne = ViewportPixels(visit);

        // Assert: pass 1 never erases, so the picture accumulates instead of showing 40 moving dots.
        visit.Warping.ShouldBeTrue();
        before.ShouldBeLessThanOrEqualTo(60);
        early.ShouldBeGreaterThan(before);
        afterPassOne.ShouldBeGreaterThan(early);
        afterPassOne.ShouldBeGreaterThan(300);
    }

    [Fact]
    public void AdvanceWarp_SecondPass_ErasesTheTrailsExceptTheLastDots()
    {
        // Arrange.
        var visit = StartWarp();
        visit.AdvanceWarp(SpaceWarp.TrailStep * 201, NoFlush);
        int afterPassOne = ViewportPixels(visit);

        // Act.
        visit.AdvanceWarp(SpaceWarp.EraseStep * 200, NoFlush);
        int afterPassTwo = ViewportPixels(visit);

        // Assert: DOS leaves the last two dots per star (the reseeded replay lags the trail by one step); the end state
        // does not depend on how the time was split.
        visit.Warping.ShouldBeFalse();
        afterPassTwo.ShouldBeLessThan(afterPassOne / 2);
        afterPassTwo.ShouldBeLessThanOrEqualTo(2 * 40 + 9);
    }

    [Fact]
    public void AdvanceWarp_DoesNotRunAFrontPollMeanwhile_AndSplitTimeGivesTheSameEndState()
    {
        // Arrange.
        var whole = StartWarp();
        var split = StartWarp();

        // Act.
        whole.AdvanceWarp(SpaceWarp.Total, NoFlush);
        for (int i = 0; i < 20_000 && split.Warping; i++)
        {
            split.BeginFrontPoll();
            split.AdvanceWarp(TimeSpan.FromMilliseconds(1), NoFlush);
        }

        // Assert.
        split.Warping.ShouldBeFalse();
        Pixels(split).ShouldBe(Pixels(whole));
    }

    [Fact]
    public void AdvanceWarp_WhileWarping_KeepsNonStarPixelsAndErasesTheCrosshair()
    {
        // Arrange: DOS never clears the viewport; a marker pixel outside every star's path must survive both passes.
        var visit = StartWarp();
        visit.Scene.DrawStar(22, 22, visible: true);
        Pixels(visit)[79 * 320 + 159].ShouldNotBe((byte)0);

        // Act.
        visit.AdvanceWarp(SpaceWarp.TrailStep, NoFlush);
        var afterStep = Pixels(visit);
        visit.AdvanceWarp(SpaceWarp.Total, NoFlush);
        var afterWarp = Pixels(visit);

        // Assert: 1c5e erases the crosshair on the first step (9 pixels around and on the centre).
        for (int offset = -2; offset <= 2; offset++)
        {
            afterStep[79 * 320 + 159 + offset].ShouldBe((byte)0);
            afterStep[(79 + offset) * 320 + 159].ShouldBe((byte)0);
        }

        afterStep[22 * 320 + 22].ShouldNotBe((byte)0);
        afterWarp[22 * 320 + 22].ShouldNotBe((byte)0);
    }

    [Fact]
    public void Hyperjump_PrintsLightspeedWhenTheWarpBegins_AndTheCompletionAfterTheLastStep()
    {
        // Arrange and act.
        var visit = StartWarp();
        string duringWarp = visit.Message;
        visit.AdvanceWarp(SpaceWarp.Total, NoFlush);
        for (int i = 0; i < 400 && visit.Message.Contains(SpaceTexts.Lightspeed); i++)
        {
            Poll(visit, 0);
            visit.Warping.ShouldBeFalse();
        }

        // Assert: 2110 prints "Lightspeed!" before the passes; 21bb overwrites it afterwards.
        duringWarp.ShouldBe(SpaceTexts.HyperJump + SpaceTexts.HyperJumpDots + SpaceTexts.Lightspeed);
        visit.Message.ShouldBe((SpaceTexts.HyperJump + SpaceTexts.HyperJumpDots + SpaceTexts.Lightspeed)[..9] + SpaceTexts.HyperJumpDone);
    }

    [Fact]
    public void AdvanceWarp_ShorterThanAStep_DrawsNothing()
    {
        // Arrange.
        var visit = StartWarp();
        var before = Pixels(visit);

        // Act.
        visit.AdvanceWarp(SpaceWarp.TrailStep - TimeSpan.FromTicks(1), NoFlush);

        // Assert.
        visit.Warping.ShouldBeTrue();
        Pixels(visit).ShouldBe(before);
    }

    private static int ViewportPixels(SpaceFlightSession visit)
    {
        var pixels = Pixels(visit);
        int count = 0;
        for (int y = 21; y < 140; y++)
        {
            for (int x = 21; x < 300; x++)
            {
                count += pixels[y * 320 + x] != 0 ? 1 : 0;
            }
        }

        return count;
    }

    private static byte[] Pixels(SpaceFlightSession visit)
    {
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.CopyPixels(pixels);
        return pixels;
    }

    // Presses V then H and runs polls until the ramp reaches the warp.
    private static SpaceFlightSession StartWarp()
    {
        var visit = Start();
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        Poll(visit, (byte)'H');
        for (int i = 0; i < 400 && !visit.Warping; i++)
        {
            Poll(visit, 0);
        }

        visit.Warping.ShouldBeTrue();
        return visit;
    }

    private static void Poll(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, NoFlush);
    }

    private static void NoFlush()
    {
    }

    private static SpaceFlightSession Start()
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x24, 500);
        SpaceFlightFixture.Word(bytes, 0x26, 6900);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x2e, 4);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0xa6, 20);
        SpaceFlightFixture.Word(bytes, 0xb0, 1000);
        SpaceFlightFixture.Word(bytes, 0xb2, 654);
        var departure = new OutSpaceDeparture(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes)));
        return SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga),
            out _,
            new JumpClock()).ShouldNotBeNull();
    }

    private sealed class JumpClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddHours(3).AddMinutes(24).AddMilliseconds(480);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
