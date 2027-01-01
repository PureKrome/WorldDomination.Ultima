using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceWarpFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class AdvanceWarpTests
{
    [Fact]
    public void AdvanceWarp_GivenTheFirstPass_ShouldLeaveAGrowingTrailForEveryStar()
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
    public void AdvanceWarp_GivenTheSecondPass_ShouldEraseTheTrailsExceptTheLastDots()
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
    public void AdvanceWarp_GivenNoFrontPollMeanwhileAndSplitTime_ShouldGiveTheSameEndState()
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
    public void AdvanceWarp_GivenWarping_ShouldKeepNonStarPixelsAndEraseTheCrosshair()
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
    public void AdvanceWarp_GivenAHyperjump_ShouldPrintLightspeedWhenTheWarpBeginsAndTheCompletionAfterTheLastStep()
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
    public void AdvanceWarp_GivenLessTimeThanAStep_ShouldDrawNothing()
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
}
