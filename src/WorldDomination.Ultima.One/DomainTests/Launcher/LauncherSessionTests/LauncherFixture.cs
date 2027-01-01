namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

internal static class LauncherFixture
{
    internal static LauncherSession Start(VideoAdapter adapter = VideoAdapter.Ega, string? originalArgument = null, byte[]? castle = null)
    {
        var session = new LauncherSession(adapter, originalArgument);
        session.Start(castle ?? new byte[session.Adapter == VideoAdapter.Cga ? 16_384 : 32_000]);
        return session;
    }

    internal static byte[] FlagBlock(LauncherSession session, int x0) =>
        [.. Enumerable.Range(0, 49).Select(i => Pixel(session, x0 + i % 7, 55 + i / 7))];

    // The ported 8x8 frames (DS:0124) drawn as 7x7 with EGA colours 10 (lit) and 11 (clear).
    internal static byte[] ExpectedFlag(int frame) =>
        [.. Enumerable.Range(0, 49).Select(i => LauncherAssets.FlagPixel(frame, i % 7, i / 7) ? (byte)10 : (byte)11)];

    internal static byte Pixel(LauncherSession session, int x, int y) => session.Pixels[y * 320 + x];

    internal static void Advance(LauncherSession session, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            session.Tick();
        }
    }

    internal static void NextPhase(LauncherSession session, LauncherPhase expected)
    {
        for (int i = 0; i < 500 && session.Phase != expected; i++)
        {
            session.Tick();
        }

        session.Phase.ShouldBe(expected);
    }
}
