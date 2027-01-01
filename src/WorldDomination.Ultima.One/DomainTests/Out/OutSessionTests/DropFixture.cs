namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class DropFixture
{
    internal const int TownLocation = 9, TownLayout = 2, CastleLocation = 33, CastleLayout = 0;

    internal static readonly (byte X, byte Y) TownPoint = InteriorDataFixture.At(TownLocation), CastlePoint = InteriorDataFixture.At(CastleLocation);

    internal const int Hits = 0x16, Strength = 0x18, Coins = 0x24, Food = 0x28, ReadiedWeapon = 0x2a, ReadiedArmour = 0x2e;

    internal const int Armours = 0x54, Weapons = 0x60, Spells = 0x80;

    internal const ushort SeedBase = 0x1234;

    // 204d: "Drop " (the first five characters of DS:0429) stays on the line, then the answer's text follows it.
    internal static string DropLine(params string[] texts)
    {
        string prompt = OutText.DropPrompt;
        return prompt[..Math.Min(5, prompt.Length)] + string.Concat(texts);
    }

    internal static int SpellCount(OutSession session) => Enumerable.Range(0, 11).Sum(index => Read(session, Spells + 2 * index));

    internal static DungeonRandom Replay(FixedClock clock, int skipped)
    {
        var random = SeededRandom(clock);
        for (int i = 0; i < skipped; i++)
        {
            random.Next(1, 255);
        }

        return random;
    }

    // Entering and the turn before the command draw too; calibrate that count from the weapon-tile castle drop.
    internal static int PreCommandDraws()
    {
        var candidates = Enumerable.Range(0, 300).ToList();
        for (int step = 0; step < 12; step++)
        {
            var clock = new FixedClock(step);
            var session = StartCastle(0x34, coins: 50, clock: clock);
            Keys(session, "DP10\r");
            int weapon = Enumerable.Range(1, 15).Single(index => Read(session, Weapons + 2 * index) == 1);
            candidates.RemoveAll(skipped => Replay(clock, skipped).Next(1, 15) != weapon);
        }

        candidates.ShouldNotBeEmpty();
        return candidates[0];
    }

    internal static int WeaponCount(OutSession session) =>
        Enumerable.Range(1, 15).Sum(weapon => Read(session, Weapons + 2 * weapon));

    internal static DungeonRandom SeededRandom(FixedClock clock) =>
        new(unchecked((ushort)(clock.RecordSeed + (DungeonRandom.ContentsSeed(clock.GetLocalNow()) - 0x6f1) % 999)));

    internal static OutSession StartTown(
        byte tile,
        int coins = 0,
        TimeProvider? clock = null,
        Action<byte[]>? patch = null)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(TownLayout * 38 + 19) * 18 + 17] = tile;
        return Begin(
            TownPoint,
            layouts,
            coins,
            clock,
            patch);
    }

    internal static OutSession StartCastle(
        byte tile,
        int coins = 0,
        TimeProvider? clock = null,
        int attributes = 0,
        Action<byte[]>? patch = null)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(CastleLayout * 38 + 0) * 18 + 9] = tile;
        return Begin(
            CastlePoint,
            layouts,
            coins,
            clock,
            record =>
            {
                for (int index = 1; index <= 6; index++)
                {
                    Word(record, Hits + 2 * index, attributes);
                }

                patch?.Invoke(record);
            });
    }

    internal static OutSession Begin(
        (byte X, byte Y) point,
        byte[] layouts,
        int coins,
        TimeProvider? clock,
        Action<byte[]>? patch)
    {
        byte[] record = InteriorDataFixture.Player(point.X, point.Y);
        Word(record, 0x38, 1); // Sound on.
        if (clock is FixedClock fixedClock)
        {
            Word(record, 0x32, fixedClock.RecordSeed);
        }

        Word(record, Hits, 9000);
        Word(record, Coins, coins);
        patch?.Invoke(record);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            Files(record, layouts),
            clock);
        session.Enter();
        InteriorDataFixture.ResetActors(session);
        return session;
    }

    internal static Func<string, int, byte[]> Files(byte[] record, byte[] layouts)
    {
        return (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "MAP.BIN" => OverworldDataFixture.CreateMap(),
            "TCD.BIN" => layouts,
            "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
            _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
        };
    }

    internal static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    internal static int Read(OutSession session, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(session.CaptureTransfer().Record.Bytes[offset..]);

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    // The clock is fixed; each step instead moves the record seed so the draws spread over the generator's range.
    internal sealed class FixedClock(int step) : TimeProvider
    {
        internal ushort RecordSeed => unchecked((ushort)(SeedBase + step * 0x1d3));
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
