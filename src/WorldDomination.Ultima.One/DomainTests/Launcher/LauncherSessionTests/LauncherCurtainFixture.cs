namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

internal static class LauncherCurtainFixture
{
    internal const int Width = LauncherSession.Width;

    internal static LauncherSession StartCurtain()
    {
        var session = Start();
        session.PressKey(DosKey.Enter);
        session.Tick();
        session.Phase.ShouldBe(LauncherPhase.Curtain);
        return session;
    }

    internal static TimeSpan Total(int from, int to)
    {
        var total = TimeSpan.Zero;
        for (int step = from; step < to; step++)
        {
            total += LauncherCurtain.StepDuration(step);
        }

        return total;
    }

    internal static byte[] ExpectedPixels(int steps)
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

    internal static int Lit(LauncherSession session, int firstRow, int rows) =>
        session.Pixels.Slice(firstRow * Width, rows * Width).ToArray().Count(pixel => pixel != 0);

    internal static LauncherSession Start(VideoAdapter adapter = VideoAdapter.Ega, byte[]? castle = null)
    {
        var session = new LauncherSession(adapter);
        session.Start(castle ?? new byte[adapter == VideoAdapter.Cga ? 16_384 : 32_000]);
        return session;
    }

    internal static void NextPhase(LauncherSession session, LauncherPhase expected)
    {
        for (int i = 0; i < 2_000 && session.Phase != expected; i++)
        {
            session.Tick();
        }

        session.Phase.ShouldBe(expected);
    }
}
