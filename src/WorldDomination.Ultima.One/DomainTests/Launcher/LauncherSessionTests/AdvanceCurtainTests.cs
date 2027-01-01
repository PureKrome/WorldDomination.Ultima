using static WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests.LauncherCurtainFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

/// <summary>The port's version footer on the title screens (#307): row 24, centred; every other line stays as in DOS.</summary>
public sealed class AdvanceCurtainTests
{
    [Fact]
    public void AdvanceCurtain_GivenTimeJustShortOfTheClearDuration_ShouldNotPlotTheFirstColumn()
    {
        // Arrange.
        var session = StartCurtain();

        // Act.
        bool changedWithinClear = session.AdvanceCurtain(LauncherCurtain.ClearDuration - TimeSpan.FromTicks(1));

        // Assert.
        changedWithinClear.ShouldBeFalse();
        Lit(session, 0, 200).ShouldBe(0);
    }

    [Fact]
    public void AdvanceCurtain_GivenTheClearIsPaidAndSomeStepsHaveElapsed_ShouldPlotOneColumnOfARowPairAtATimeTopThenBottom()
    {
        // Arrange.
        int stepsDrawn = 3 * LauncherCurtain.Columns + 100;
        var session = StartCurtain();
        var next = StartCurtain();

        // Act.
        session.AdvanceCurtain(LauncherCurtain.ClearDuration + Total(0, stepsDrawn));
        next.AdvanceCurtain(LauncherCurtain.ClearDuration + Total(0, stepsDrawn + 1) - TimeSpan.FromTicks(1));
        var expected = ExpectedPixels(stepsDrawn);

        // Assert.
        session.Phase.ShouldBe(LauncherPhase.Curtain);
        session.Pixels.ToArray().ShouldBe(expected);
        next.Pixels.ToArray().ShouldBe(expected); // A column is plotted only once its own time has been paid.
    }

    [Fact]
    public void AdvanceCurtain_GivenTheWholeCurtainDurationHasElapsed_ShouldDrawTheWholeLogoAndStartTheCredits()
    {
        // Arrange.
        var session = StartCurtain();

        // Act.
        bool changed = session.AdvanceCurtain(LauncherCurtain.ClearDuration + LauncherCurtain.RevealDuration);

        // Assert.
        changed.ShouldBeTrue();
        session.Phase.ShouldBe(LauncherPhase.Credits);
        session.Text.Count.ShouldBe(4);
        session.Pixels.ToArray().ShouldBe(ExpectedPixels(LauncherCurtain.Steps));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(1_000)]
    [InlineData(549_255)]
    public void AdvanceCurtain_GivenAnyChunkSizeOfTime_ShouldReachTheSamePictureAtTheSameTotalTime(int chunkTicks)
    {
        // Arrange.
        var whole = StartCurtain();
        var split = StartCurtain();
        var total = LauncherCurtain.ClearDuration + LauncherCurtain.RevealDuration / 2;
        var chunk = TimeSpan.FromTicks(chunkTicks);

        // Act.
        whole.AdvanceCurtain(total);
        var paid = TimeSpan.Zero;
        while (paid + chunk <= total)
        {
            split.AdvanceCurtain(chunk);
            paid += chunk;
        }

        split.AdvanceCurtain(total - paid);

        // Assert.
        split.Pixels.ToArray().ShouldBe(whole.Pixels.ToArray());
        split.Phase.ShouldBe(LauncherPhase.Curtain);
    }

    [Fact]
    public void AdvanceCurtain_GivenAVersion_ShouldAddTheFooterToTheCreditsAndNothingElse()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Cga, null, "0.1.0");
        session.Start(new byte[16_384]);
        for (int i = 0; i < 500 && session.Phase != LauncherPhase.FirstIntro; i++)
        {
            session.Tick();
        }

        session.PressKey(DosKey.Enter);
        session.Tick();
        session.AdvanceCurtain(LauncherCurtain.ClearDuration + LauncherCurtain.RevealDuration);

        // Assert.
        session.Phase.ShouldBe(LauncherPhase.Credits);
        session.Text.Count.ShouldBe(5);
        session.Text[^1].ShouldBe(new ScreenText(13, 24, "Version 0.1.0", 3));
    }
}
