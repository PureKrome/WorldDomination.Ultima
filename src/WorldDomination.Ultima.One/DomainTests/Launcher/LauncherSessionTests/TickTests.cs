using static WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests.LauncherCurtainFixture;
using static WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests.LauncherFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

public sealed class TickTests
{
    [Fact]
    public void Tick_GivenAKeyIsPressedDuringTheFizzle_ShouldClearTheLogoRowsBeforeTheCurtain()
    {
        // Arrange.
        var session = LauncherCurtainFixture.Start();
        LauncherCurtainFixture.NextPhase(session, LauncherPhase.Fizzle);
        session.Tick();
        int litBefore = Lit(session, 0, 200);
        session.PressKey(DosKey.Enter);

        // Act.
        session.Tick();

        // Assert.
        litBefore.ShouldBeGreaterThan(0);
        session.Phase.ShouldBe(LauncherPhase.Curtain);
        Lit(session, 0, 200).ShouldBe(0);
    }

    [Fact]
    public void Tick_GivenAKeyIsPressedDuringTheCastle_ShouldClearTheWholeScreenBeforeTheCurtain()
    {
        // Arrange.
        var castle = new byte[16_384];
        Array.Fill(castle, (byte)0xFF);
        var session = LauncherCurtainFixture.Start(VideoAdapter.Cga, castle);
        LauncherCurtainFixture.NextPhase(session, LauncherPhase.Castle);
        int litBefore = Lit(session, 0, 200);
        session.PressKey(DosKey.Enter);

        // Act.
        LauncherCurtainFixture.NextPhase(session, LauncherPhase.Curtain);

        // Assert.
        litBefore.ShouldBeGreaterThan(0);
        Lit(session, 0, 200).ShouldBe(0);
    }

    [Fact]
    public void Tick_GivenTheCurtainPhase_ShouldFinishWithinOneTimerTickOfTheCalibratedTime()
    {
        // Arrange.
        var session = StartCurtain();
        double calibrated = (LauncherCurtain.ClearDuration + LauncherCurtain.RevealDuration).TotalSeconds;
        int ticks = 0;

        // Act.
        while (session.Phase == LauncherPhase.Curtain)
        {
            session.Tick();
            ticks++;
        }

        // Assert.
        double seconds = ticks / LauncherSession.TicksPerSecond;
        seconds.ShouldBeGreaterThanOrEqualTo(calibrated);
        seconds.ShouldBeLessThan(calibrated + 1 / LauncherSession.TicksPerSecond);
    }

    [Fact]
    public void Tick_GivenTheFizzleAndCurtainPhases_ShouldUseTheOriginalSplitAndFixup()
    {
        // Arrange.
        var session = LauncherFixture.Start();
        LauncherFixture.NextPhase(session, LauncherPhase.LogoPause);

        // Act.
        var fizzle = new[] { Pixel(session, 89, 51), Pixel(session, 218, 21), Pixel(session, 219, 21), Pixel(session, 219, 71) };
        LauncherFixture.NextPhase(session, LauncherPhase.Presents);
        LauncherFixture.NextPhase(session, LauncherPhase.FirstIntro);
        session.PressKey(DosKey.Enter);
        session.Tick();
        var phaseAfterKey = session.Phase;
        LauncherFixture.NextPhase(session, LauncherPhase.Credits);
        var curtain = new[] { Pixel(session, 218, 21), Pixel(session, 219, 71), Pixel(session, 218, 81) };

        // Assert.
        fizzle[0].ShouldBe((byte)9); // Cell zero is unreachable in the LFSR and is plotted explicitly.
        fizzle[1].ShouldBe((byte)9); // Last pixel of the left table.
        fizzle[2].ShouldBe((byte)9); // First pixel of the right table.
        fizzle[3].ShouldBe((byte)0); // Fizzle reads the right table from column 199, the curtain from 198.
        phaseAfterKey.ShouldBe(LauncherPhase.Curtain);
        curtain.ShouldBe(new byte[] { 9, 9, 9 }); // The curtain reads the right table from column 198.
    }

    [Fact]
    public void Tick_GivenTheCreditsHaveShownForSixtyTicks_ShouldHandOffWithTheOriginalArgument()
    {
        // Arrange.
        var session = LauncherFixture.Start(originalArgument: "c-custom");
        session.PressKey(DosKey.Enter);
        LauncherFixture.NextPhase(session, LauncherPhase.Curtain);
        LauncherFixture.NextPhase(session, LauncherPhase.Credits);
        var creditLines = session.Text.ToList();

        // Act.
        session.PressKey(DosKey.Enter);
        Advance(session, 59);
        var handoffBeforeLastTick = session.Handoff;
        session.Tick();
        bool changedAfterHandoff = session.Tick();

        // Assert.
        creditLines.Count.ShouldBe(4);
        creditLines.ShouldAllBe(line => line.Color == 3);
        handoffBeforeLastTick.ShouldBeNull();
        session.Handoff.ShouldBe(new GenHandoff(VideoAdapter.Cga, "c-custom"));
        changedAfterHandoff.ShouldBeFalse();
    }

    [Fact]
    public void Tick_GivenACgaCastle_ShouldDecodeInterleavedRowsAndPollAfterTheFlagDelay()
    {
        // Arrange.
        var bytes = new byte[16_384];
        bytes[0] = 0b_01_10_11_00;
        bytes[0x2000] = 0b_11_00_10_01;
        var session = LauncherFixture.Start(VideoAdapter.Cga, castle: bytes);

        // Act.
        LauncherFixture.NextPhase(session, LauncherPhase.Castle);
        byte[] firstRow = session.Pixels[..4].ToArray();
        byte[] interleavedRow = session.Pixels.Slice(320, 4).ToArray();
        session.PressKey(DosKey.Enter);
        Advance(session, 2);
        var phaseDuringDelay = session.Phase;
        session.Tick();

        // Assert.
        firstRow.ShouldBe(new byte[] { 1, 2, 3, 0 });
        interleavedRow.ShouldBe(new byte[] { 3, 0, 2, 1 });
        phaseDuringDelay.ShouldBe(LauncherPhase.Castle);
        session.Phase.ShouldBe(LauncherPhase.Curtain);
    }

    [Theory]
    [InlineData(VideoAdapter.Ega)]
    [InlineData(VideoAdapter.Tandy)]
    public void Tick_GivenAPackedCastle_ShouldAnimateTheFlagsAndRestoreThePaletteAfterOneHundredFrames(VideoAdapter adapter)
    {
        // Arrange.
        var bytes = new byte[32_000];
        bytes[160] = 0xab;
        var session = LauncherFixture.Start(adapter, castle: bytes);
        int normalBlue = session.Palette[1];
        LauncherFixture.NextPhase(session, LauncherPhase.FirstIntro);

        // Act.
        Advance(session, 74);
        var phaseBeforeFirstIntroEnds = session.Phase;
        session.Tick();
        var secondIntroPhase = session.Phase;
        Advance(session, 74);
        var phaseBeforeSecondIntroEnds = session.Phase;
        session.Tick();
        var castlePhase = session.Phase;
        int castleBlue = session.Palette[1];
        var firstFlagPixels = new[] { Pixel(session, 0, 1), Pixel(session, 1, 1) };
        Advance(session, 3);
        // Seed zero starts with sprite indices 1, 1, 2, 1.
        var firstFrame = new[] { FlagBlock(session, 123), FlagBlock(session, 196) };
        Advance(session, 3);
        var secondFrame = new[] { FlagBlock(session, 123), FlagBlock(session, 196) };
        Advance(session, 293);
        var phaseBeforeFizzle = session.Phase;
        session.Tick();

        // Assert.
        phaseBeforeFirstIntroEnds.ShouldBe(LauncherPhase.FirstIntro);
        secondIntroPhase.ShouldBe(LauncherPhase.SecondIntro);
        phaseBeforeSecondIntroEnds.ShouldBe(LauncherPhase.SecondIntro);
        castlePhase.ShouldBe(LauncherPhase.Castle);
        castleBlue.ShouldBe(0x005555);
        firstFlagPixels.ShouldBe(new byte[] { 10, 11 });
        firstFrame.ShouldBe([ExpectedFlag(1), ExpectedFlag(1)]);
        secondFrame.ShouldBe([ExpectedFlag(2), ExpectedFlag(1)]);
        phaseBeforeFizzle.ShouldBe(LauncherPhase.Castle);
        session.Phase.ShouldBe(LauncherPhase.Fizzle);
        session.Palette[1].ShouldBe(normalBlue);
        Pixel(session, 125, 55).ShouldBe((byte)0);
    }
}
