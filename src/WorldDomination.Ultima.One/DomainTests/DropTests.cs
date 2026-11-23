using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>OUT 204d D)rop with the 1bc0 pence, 1ae4 castle, 1d71 weapon and 1edf armour branches. Synthetic data only.</summary>
public sealed class DropTests
{
    private const int TownLocation = 9, TownLayout = 2, CastleLocation = 33, CastleLayout = 0, Data = 0xd680;
    private const byte TownX = 71, TownY = 80, CastleX = 125, CastleY = 122;
    private const int Hits = 0x16, Strength = 0x18, Coins = 0x24, Food = 0x28, ReadiedWeapon = 0x2a, ReadiedArmour = 0x2e;
    private const int Armours = 0x54, Weapons = 0x60, Spells = 0x80;
    private const ushort SeedBase = 0x1234;

    // 204d: "Drop " (the first five characters of DS:0429) stays on the line, then the answer's text follows it.
    private static string DropLine(params int[] offsets)
    {
        string prompt = OutMessageFixture.Text(0x429);
        return prompt[..Math.Min(5, prompt.Length)] + string.Concat(offsets.Select(OutMessageFixture.Text));
    }

    [Fact]
    public void Drop_Outdoors_PrintsDropQuestionWithSound1AndTakesATurn()
    {
        // Arrange.
        byte[] record = InteriorDataFixture.Player(TownX, TownY);
        Word(record, 0x38, 1);
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 2), Files(record, InteriorDataFixture.Layouts(), TownLocation, TownX, TownY, TownLayout));
        session.TakeSounds();
        uint turns = session.Turns;

        // Act.
        session.Interact('D').ShouldBeTrue();

        // Assert.
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldBe(OutMessageFixture.Text(0x423));
        session.TakeSounds().ShouldBe([1]);
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Drop_InTown_AsksForPenceWeaponOrArmour()
    {
        // Arrange.
        var session = StartTown(0x04);

        // Act.
        Keys(session, "d");

        // Assert.
        session.IsInteracting.ShouldBeTrue();
        session.InteractionText.ShouldBe(OutMessageFixture.Text(0x429));
    }

    [Fact]
    public void Drop_UnknownChoice_PrintsNothing()
    {
        // Arrange.
        var session = StartTown(0x04);

        // Act.
        Keys(session, "DX");

        // Assert.
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldBe(DropLine(0x220));
    }

    [Fact]
    public void DropPence_Zero_PrintsNone()
    {
        // Arrange.
        var session = StartTown(0x33, coins: 50);

        // Act.
        Keys(session, "DP");
        string prompt = session.InteractionText;
        Keys(session, "\r");

        // Assert.
        prompt.ShouldBe(DropLine(0x3d7));
        session.InteractionText.ShouldBe(DropLine(0x3d7, 0x3df));
        Read(session, Coins).ShouldBe(50);
    }

    [Fact]
    public void DropPence_MoreThanOwned_RefusesWithSound1AndKeepsCoins()
    {
        // Arrange.
        var session = StartTown(0x33, coins: 50);
        session.TakeSounds();

        // Act.
        Keys(session, "DP51\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutMessageFixture.Text(0x3e4)]);
        Read(session, Coins).ShouldBe(50);
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void DropPence_TownOffTileThree_PrintsOkButStillPaysCoins()
    {
        // Arrange.
        var session = StartTown(0x04, coins: 50);
        session.TakeSounds();
        int hits = Read(session, Hits);

        // Act.
        Keys(session, "DP20\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutMessageFixture.Text(0x3cb)]);
        Read(session, Coins).ShouldBe(30);
        Read(session, Hits).ShouldBe(hits);
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void DropPence_TownTileThree_GivesOneAndAHalfHitPointsPerPenceThenMaybeASpell()
    {
        // Arrange. A fixed clock gives a fixed seed; vary it to see both outcomes of the 16/255 draw.
        var outcomes = new HashSet<string>();
        for (int step = 0; step < 300 && outcomes.Count < 2; step++)
        {
            var session = StartTown(0x33, coins: 100, clock: new FixedClock(step));
            session.TakeSounds();
            int hits = Read(session, Hits);
            int spells = Enumerable.Range(0, 11).Sum(index => Read(session, Spells + 2 * index));

            // Act.
            Keys(session, "DP10\r");

            // Assert.
            Read(session, Hits).ShouldBe(hits + 15);
            Read(session, Coins).ShouldBe(90);
            session.TakeSounds().ShouldBe([5]);
            string message = session.TurnMessages.Single();
            int gained = Enumerable.Range(0, 11).Sum(index => Read(session, Spells + 2 * index)) - spells;
            (message, gained).ShouldBeOneOf((OutMessageFixture.Text(0x3cf), 0), (OutMessageFixture.Text(0x3fd), 1));
            if (gained == 1)
            {
                // Spell 3 becomes 4, and the word written sits one entry past the table index (DS:3afa + 2 * spell).
                Read(session, Spells + 2 * 4).ShouldBe(0);
                Read(session, Spells + 2 * 1).ShouldBe(0);
            }

            outcomes.Add(message);
        }

        outcomes.ShouldBe([OutMessageFixture.Text(0x3cf), OutMessageFixture.Text(0x3fd)], ignoreOrder: true);
    }

    [Fact]
    public void DropPence_TownTileThree_DrawsTheSpellChanceBeforeTheSpell()
    {
        // Arrange. Run many seeds and record what the command did; the draws before it are unknown, so look for
        // the single skip count at which "chance, then spell" explains every run.
        var runs = new List<(FixedClock Clock, int Spell)>();
        for (int step = 0; step < 400; step++)
        {
            var clock = new FixedClock(step);
            var session = StartTown(0x33, coins: 100, clock: clock);

            // Act.
            Keys(session, "DP10\r");

            // Assert. A granted spell raises one word by one, one entry past the table index (DS:3afa + 2 * spell).
            int granted = Enumerable.Range(0, 11).SingleOrDefault(index => index > 0 && Read(session, Spells + 2 * index) == 1);
            session.TurnMessages.ShouldBe([OutMessageFixture.Text(granted == 0 ? 0x3cf : 0x3fd)]);
            runs.Add((clock, granted));
        }

        int[] skips =
        [
            .. Enumerable.Range(0, 300).Where(skipped => runs.All(run =>
            {
                var expected = Replay(run.Clock, skipped);
                if (expected.Next(1, 255) >= 17)
                {
                    return run.Spell == 0;
                }

                int spell = expected.Next(1, 7);
                return run.Spell == (spell == 3 ? 4 : spell) + 1;
            }))
        ];
        runs.Count(run => run.Spell != 0).ShouldBeGreaterThan(5);
        skips.ShouldNotBeEmpty();
    }

    private static int SpellCount(OutSession session) => Enumerable.Range(0, 11).Sum(index => Read(session, Spells + 2 * index));

    private static DungeonRandom Replay(FixedClock clock, int skipped)
    {
        var random = SeededRandom(clock);
        for (int i = 0; i < skipped; i++)
        {
            random.Next(1, 255);
        }

        return random;
    }

    // Entering and the turn before the command draw too; calibrate that count from the weapon-tile castle drop.
    private static int PreCommandDraws()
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

    [Fact]
    public void DropPence_CastleOffTile_PrintsOkWithoutSound()
    {
        // Arrange.
        var session = StartCastle(0x04, coins: 50);
        session.TakeSounds();

        // Act.
        Keys(session, "DP20\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutMessageFixture.Text(0x3cb)]);
        Read(session, Coins).ShouldBe(30);
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void DropPence_CastleTileFive_AddsThreeFoodPerPence()
    {
        // Arrange.
        var session = StartCastle(0x35, coins: 50);
        session.TakeSounds();
        int food = Read(session, Food);

        // Act.
        Keys(session, "DP7\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutMessageFixture.Text(0x3cf)]);
        Read(session, Food).ShouldBe(food + 21);
        session.TakeSounds().ShouldBe([5]);
    }

    [Fact]
    public void DropPence_CastleTileFour_NeedsTenPenceForARandomWeapon()
    {
        // Arrange.
        var small = StartCastle(0x34, coins: 50);
        var large = StartCastle(0x34, coins: 50);

        // Act.
        Keys(small, "DP9\r");
        Keys(large, "DP10\r");

        // Assert.
        small.TurnMessages.ShouldBe([OutMessageFixture.Text(0x3cf)]);
        WeaponCount(small).ShouldBe(0);
        large.TurnMessages.ShouldBe([OutMessageFixture.Text(0x3cf)]);
        WeaponCount(large).ShouldBe(1);
    }

    [Fact]
    public void DropPence_CastleTileThree_RaisesOneRandomAttributeByPenceOverTenCappedAtNinetyNine()
    {
        // Arrange.
        int skipped = PreCommandDraws();
        for (int step = 0; step < 12; step++)
        {
            var clock = new FixedClock(step);
            var session = StartCastle(0x33, coins: 500, clock: clock, attributes: 95);
            int selector = Replay(clock, skipped).Next(1, 6);

            // Act.
            Keys(session, "DP100\r");

            // Assert. Only the drawn word moves, +10 capped at 99.
            for (int index = 1; index <= 6; index++)
            {
                Read(session, Hits + 2 * index).ShouldBe(index == selector ? 99 : 95);
            }

            session.TurnMessages.ShouldBe([OutMessageFixture.Text(0x3cf)]);
        }
    }

    [Fact]
    public void DropWeapon_ListsOwnedWeaponsAndDecrementsTheChosenOne()
    {
        // Arrange.
        var session = StartTown(0x04, patch: record =>
        {
            Word(record, Weapons + 2 * 2, 3);
            Word(record, Weapons + 2 * 5, 1);
        });

        // Act.
        Keys(session, "DW");
        string prompt = session.InteractionText;
        string[] lines = [.. session.InteractionLines];
        Keys(session, "C");

        // Assert.
        prompt.ShouldBe(DropLine(0x40e));
        lines.Length.ShouldBe(2);
        lines[0].ShouldStartWith("c" + OutMessageFixture.Text(0x417));
        lines[1].ShouldStartWith("f" + OutMessageFixture.Text(0x417));
        Read(session, Weapons + 2 * 2).ShouldBe(2);
        Read(session, Weapons + 2 * 5).ShouldBe(1);
        session.IsInteracting.ShouldBeFalse();
    }

    [Fact]
    public void DropWeapon_LastOfTheReadiedWeapon_UnreadiesItToHands()
    {
        // Arrange.
        var session = StartTown(0x04, patch: record =>
        {
            Word(record, Weapons + 2 * 2, 1);
            Word(record, ReadiedWeapon, 2);
        });

        // Act.
        Keys(session, "DWc");

        // Assert.
        Read(session, Weapons + 2 * 2).ShouldBe(0);
        Read(session, ReadiedWeapon).ShouldBe(0);
    }

    [Fact]
    public void DropWeapon_NotTheReadiedOne_KeepsTheReadiedWeapon()
    {
        // Arrange.
        var session = StartTown(0x04, patch: record =>
        {
            Word(record, Weapons + 2 * 2, 1);
            Word(record, Weapons + 2 * 3, 1);
            Word(record, ReadiedWeapon, 3);
        });

        // Act.
        Keys(session, "DWc");

        // Assert.
        Read(session, ReadiedWeapon).ShouldBe(3);
    }

    [Fact]
    public void DropWeapon_NoneOwnedOrBadKey_PrintsNone()
    {
        // Arrange.
        var empty = StartTown(0x04);
        var owned = StartTown(0x04, patch: record => Word(record, Weapons + 2 * 2, 1));

        // Act.
        Keys(empty, "DW");
        Keys(owned, "DWd");

        // Assert. Hands (index 0) are never listed, and DOS lowercases the reply before subtracting 'a'.
        empty.IsInteracting.ShouldBeFalse();
        empty.InteractionText.ShouldBe(DropLine(0x40e, 0x3df));
        owned.InteractionText.ShouldBe(DropLine(0x40e, 0x3df));
        Read(owned, Weapons + 2 * 2).ShouldBe(1);
    }

    [Fact]
    public void DropArmour_ReadiedLastItem_UnreadiesItAndAcceptsAnUppercaseKey()
    {
        // Arrange.
        var session = StartCastle(0x04, patch: record =>
        {
            Word(record, Armours + 2 * 3, 1);
            Word(record, ReadiedArmour, 3);
        });

        // Act.
        Keys(session, "DA");
        string[] lines = [.. session.InteractionLines];
        string prompt = session.InteractionText;
        Keys(session, "D");

        // Assert.
        prompt.ShouldBe(DropLine(0x41a));
        lines.Length.ShouldBe(1);
        lines[0].ShouldStartWith("d" + OutMessageFixture.Text(0x417));
        Read(session, Armours + 2 * 3).ShouldBe(0);
        Read(session, ReadiedArmour).ShouldBe(0);
    }

    [Fact]
    public void Drop_TakesATurnPerCommand()
    {
        // Arrange.
        var session = StartTown(0x04, coins: 5);
        uint turns = session.Turns;

        // Act.
        Keys(session, "DP1\r");

        // Assert.
        session.Turns.ShouldBe(turns + 1);
    }

    private static int WeaponCount(OutSession session) =>
        Enumerable.Range(1, 15).Sum(weapon => Read(session, Weapons + 2 * weapon));

    private static DungeonRandom SeededRandom(FixedClock clock) =>
        new(unchecked((ushort)(clock.RecordSeed + (DungeonRandom.ContentsSeed(clock.GetLocalNow()) - 0x6f1) % 999)));

    private static OutSession StartTown(
        byte tile,
        int coins = 0,
        TimeProvider? clock = null,
        Action<byte[]>? patch = null)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(TownLayout * 38 + 19) * 18 + 17] = tile;
        return Begin(
            TownLocation,
            TownX,
            TownY,
            TownLayout,
            layouts,
            coins,
            clock,
            patch);
    }

    private static OutSession StartCastle(
        byte tile,
        int coins = 0,
        TimeProvider? clock = null,
        int attributes = 0,
        Action<byte[]>? patch = null)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(CastleLayout * 38 + 0) * 18 + 9] = tile;
        return Begin(
            CastleLocation,
            CastleX,
            CastleY,
            CastleLayout,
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

    private static OutSession Begin(
        int location,
        byte x,
        byte y,
        int layout,
        byte[] layouts,
        int coins,
        TimeProvider? clock,
        Action<byte[]>? patch)
    {
        byte[] record = InteriorDataFixture.Player(x, y);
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
            Files(record, layouts, location, x, y, layout),
            clock);
        session.Enter();
        return session;
    }

    private static Func<string, int, byte[]> Files(byte[] record, byte[] layouts, int location, byte x, byte y, int layout)
    {
        byte[] exe = InteriorDataFixture.Executable(location, x, y, layout);
        return (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "OUT.EXE" => exe,
            "MAP.BIN" => OverworldDataFixture.CreateMap(),
            "TCD.BIN" => layouts,
            "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
            _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
        };
    }

    private static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    private static int Read(OutSession session, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(session.CaptureTransfer().Record.Bytes[offset..]);

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    // The clock is fixed; each step instead moves the record seed so the draws spread over the generator's range.
    private sealed class FixedClock(int step) : TimeProvider
    {
        internal ushort RecordSeed => unchecked((ushort)(SeedBase + step * 0x1d3));
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
