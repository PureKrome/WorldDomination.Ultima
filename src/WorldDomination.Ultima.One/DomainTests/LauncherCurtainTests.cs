using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public class LauncherCurtainTests
{
    private const int Width = LauncherSession.Width;

    [Fact]
    public void KeyDuringFizzle_ClearsTheLogoRowsBeforeTheCurtain()
    {
        // Arrange.
        var session = Start();
        NextPhase(session, LauncherPhase.Fizzle);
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
    public void KeyDuringCastle_ClearsTheWholeScreenBeforeTheCurtain()
    {
        // Arrange.
        var castle = new byte[16_384];
        Array.Fill(castle, (byte)0xFF);
        var session = Start(VideoAdapter.Cga, castle);
        NextPhase(session, LauncherPhase.Castle);
        int litBefore = Lit(session, 0, 200);
        session.PressKey(DosKey.Enter);

        // Act.
        NextPhase(session, LauncherPhase.Curtain);

        // Assert.
        litBefore.ShouldBeGreaterThan(0);
        Lit(session, 0, 200).ShouldBe(0);
    }

    [Fact]
    public void Curtain_PaysForTheClearBeforeTheFirstColumnIsPlotted()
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
    public void Curtain_PlotsOneColumnOfARowPairAtATime_TopThenBottom()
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
    public void Curtain_FinishedStep_DrawsTheWholeLogoAndStartsTheCredits()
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
    public void Curtain_SplitIntoAnyTickSize_ReachesTheSamePictureAtTheSameTotalTime(int chunkTicks)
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
    public void Tick_Curtain_FinishesWithinOneTimerTickOfTheCalibratedTime()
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
    public void Timing_FollowsTheListingInstructionCounts()
    {
        // Arrange.
        int lit = 0;
        for (int row = 0; row < LauncherCurtain.Rows; row++)
        {
            for (int column = 0; column < LauncherCurtain.Columns; column++)
            {
                lit += LauncherAssets.LogoPixel(row, column, fizzle: false) ? 1 : 0;
            }
        }

        // Act.
        long instructions = 0;
        for (int step = 0; step < LauncherCurtain.Steps; step++)
        {
            instructions += LauncherCurtain.StepInstructions(step);
        }

        // Assert.
        LauncherCurtain.ClearDuration.ShouldBe(TimeSpan.FromMicroseconds(2 * (84 + 64 * 101)));
        long loops = 32 * (198L * 31 + 77 * 35 + 4 + 3);
        instructions.ShouldBe(loops + 47L * lit);
        LauncherCurtain.RevealDuration.ShouldBe(TimeSpan.FromMicroseconds(2 * instructions));
    }

    private static LauncherSession StartCurtain()
    {
        var session = Start();
        session.PressKey(DosKey.Enter);
        session.Tick();
        session.Phase.ShouldBe(LauncherPhase.Curtain);
        return session;
    }

    private static TimeSpan Total(int from, int to)
    {
        var total = TimeSpan.Zero;
        for (int step = from; step < to; step++)
        {
            total += LauncherCurtain.StepDuration(step);
        }

        return total;
    }

    private static byte[] ExpectedPixels(int steps)
    {
        var pixels = new byte[Width * LauncherSession.Height];
        for (int step = 0; step < steps; step++)
        {
            var (pair, column) = Math.DivRem(step, LauncherCurtain.Columns);
            foreach (int row in new[] { pair, 63 - pair })
            {
                if (LauncherAssets.LogoPixel(row, column, fizzle: false))
                {
                    pixels[(20 + row) * Width + 20 + column] = 9;
                }
            }
        }

        return pixels;
    }

    private static int Lit(LauncherSession session, int firstRow, int rows) =>
        session.Pixels.Slice(firstRow * Width, rows * Width).ToArray().Count(pixel => pixel != 0);

    private static LauncherSession Start(VideoAdapter adapter = VideoAdapter.Ega, byte[]? castle = null)
    {
        var session = new LauncherSession(adapter);
        session.Start(castle ?? new byte[adapter == VideoAdapter.Cga ? 16_384 : 32_000]);
        return session;
    }

    private static void NextPhase(LauncherSession session, LauncherPhase expected)
    {
        for (int i = 0; i < 2_000 && session.Phase != expected; i++)
        {
            session.Tick();
        }

        session.Phase.ShouldBe(expected);
    }
}
