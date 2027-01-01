namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

internal static class SpaceWarpFixture
{
    internal static int ViewportPixels(SpaceFlightSession visit)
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

    internal static byte[] Pixels(SpaceFlightSession visit)
    {
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.CopyPixels(pixels);
        return pixels;
    }

    // Presses V then H and runs polls until the ramp reaches the warp.
    internal static SpaceFlightSession StartWarp()
    {
        var visit = Start();
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
        Poll(visit, (byte)'H');
        for (int i = 0; i < 400 && !visit.Warping; i++)
        {
            Poll(visit, 0);
        }

        visit.Warping.ShouldBeTrue();
        return visit;
    }

    internal static void Poll(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, NoFlush);
    }

    internal static void NoFlush()
    {
    }

    internal static SpaceFlightSession Start()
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

    internal sealed class JumpClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddHours(3).AddMinutes(24).AddMilliseconds(480);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
