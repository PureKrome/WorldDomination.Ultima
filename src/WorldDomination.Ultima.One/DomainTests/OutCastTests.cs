using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Sound;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>OUT cmd_cast (19ff) outside dungeons: prayer (1769) and the outdoor Magic Missile and Kill (18fc).</summary>
public sealed class OutCastTests
{
    private const int Data = 0xd680, Text = 0x3740;
    private const int Wisdom = 0x20, Intelligence = 0x22, Class = 0x12, HitPoints = 0x16, Food = 0x28;
    private const int ReadiedSpell = 0x2c, SpellsOwned = 0x80, Seed = 0x32, Sound = 0x38;
    private const int FirstObject = 0xc4, ObjectCount = 0xaa;
    private const int Monster = 19, Wizard = 2, Cleric = 1;
    private const int MissSeed = 0, PassSeed = 2896; // Seeds found by running the fixture: the first draw is above 25 and 50, or below 25.

    [Fact]
    public void BeginCast_PrayerWithLowHitPoints_RaisesThemToFifteenAfterTheIncantation()
    {
        // Arrange.
        byte[] record = Player(0, owned: 0);
        Word(record, HitPoints, 5);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. 1769: incantation DS:2b56[0], DS:0332, sound 5, no charge used.
        result.ShouldBe(OutCastResult.Blessed);
        session.CastLine.ShouldBe(OutText.CastWord + "Prayer");
        session.TurnMessages.ShouldBe(["POTENTIS-LAUDIS!", OutText.ShazamSpaced]);
        session.HitPoints.ShouldBe(15);
        session.TakeSounds().ShouldBe([5]);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void BeginCast_PrayerWithLowFood_RaisesFoodToFifteen()
    {
        // Arrange.
        byte[] record = Player(0, owned: 0);
        Word(record, Food, 5);
        var session = Start(record);

        // Act.
        var result = session.BeginCast();

        // Assert. Food is checked only when hit points are at least 15. Ten turns pass before it can fall again.
        result.ShouldBe(OutCastResult.Blessed);
        session.Food.ShouldBeInRange(14, 15);
        session.TurnMessages.ShouldBe(["POTENTIS-LAUDIS!", OutText.ShazamSpaced]);
    }

    [Theory]
    [InlineData(PassSeed, 58, Monster, OutCastResult.Banished, new[] { 5 })]
    [InlineData(PassSeed, 59, Monster, OutCastResult.PrayerIgnored, new[] { 6 })] // Two squares away is out of reach.
    [InlineData(PassSeed, 60, 0x17, OutCastResult.Banished, new[] { 5 })] // Tile 0x17 reaches three squares.
    [InlineData(MissSeed, 58, Monster, OutCastResult.PrayerIgnored, new[] { 6 })] // The 25% roll failed.
    public void BeginCast_PrayerWithFullVitals_RemovesANearbyMonsterOnlyAfterTheQuarterRoll(
        int seed,
        int monsterX,
        int tile,
        OutCastResult expected,
        int[] sounds)
    {
        // Arrange.
        byte[] record = Player(0, owned: 0);
        Word(record, Seed, seed);
        AddObject(record, 1, tile, monsterX, 22, 5);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. 1769 draws random(1, 100) < 25, then 8194 range-checks the objects in order.
        result.ShouldBe(expected);
        session.TurnMessages[0].ShouldBe("POTENTIS-LAUDIS!");
        session.TurnMessages[1].ShouldBe(expected == OutCastResult.Banished ? OutText.MonsterRemoved : OutText.PrayerIgnored);
        session.TakeSounds().Take(1).ShouldBe(sounds);
    }

    [Fact]
    public void BeginCast_SpellWithoutCharges_IsUsedUpWithSoundSix()
    {
        // Arrange.
        var session = Start(Player(3, owned: 0));
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. 19ff: DS:0394 and sound 6.
        result.ShouldBe(OutCastResult.UsedUp);
        session.CastLine.ShouldBe(OutText.CastWord + "Magic Missile");
        session.TurnMessages.ShouldBe([OutText.UsedUp]);
        session.TakeSounds().ShouldBe([6]);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void BeginCast_DungeonSpellOutdoors_SpendsTheChargeAndFailsWithSoundSix()
    {
        // Arrange.
        var session = Start(Player(5, owned: 2));
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. The charge goes before the outdoor check (19ff).
        result.ShouldBe(OutCastResult.DungeonSpellOnly);
        session.TurnMessages.ShouldBe([OutText.DungeonSpellOnly]);
        Owned(session, 5).ShouldBe(1);
        session.TakeSounds().ShouldBe([6]);
    }

    [Theory]
    [InlineData(3, OutText.MissileIncantation)]
    [InlineData(10, OutText.KillIncantation)]
    public void BeginCast_ClericWithADirection_AlwaysSucceedsAndKillsAdjacentMonster(int spell, string incantation)
    {
        // Arrange. Class 1 skips the Wisdom roll (18fc tests [3a8a] == 1); the hit chance is 101.
        byte[] record = Player(spell, owned: 2);
        Word(record, Class, Cleric);
        Word(record, Wisdom, 0);
        Word(record, Intelligence, 30);
        AddObject(record, 1, Monster, 58, 22, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. Sound 5 first, then 0cf3's swing sound 7 and the kill's sound 2.
        result.ShouldBe(OutCastResult.Killed);
        session.CastLine.ShouldEndWith(OutText.ColonSpace + "East");
        session.TurnMessages[0].ShouldBe(incantation);
        session.TakeSounds().Take(3).ShouldBe([5, 7, 2]);
        Owned(session, spell).ShouldBe(1);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void BeginCast_ThreeSquaresAway_FliesWithoutATarget()
    {
        // Arrange.
        byte[] record = Player(10, owned: 1);
        Word(record, Class, Cleric);
        AddObject(record, 1, Monster, 61, 22, 5);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. The ray covers three squares (0cf3 range 3).
        result.ShouldBe(OutCastResult.NoTarget);
        session.TakeSounds().Take(2).ShouldBe([5, 7]);
    }

    [Fact]
    public void BeginCast_NonClericRollingAboveWisdomPlusFifty_FailsWithSoundSix()
    {
        // Arrange.
        byte[] record = Player(10, owned: 1);
        Word(record, Class, Wizard);
        Word(record, Wisdom, 0);
        Word(record, Seed, MissSeed);
        AddObject(record, 1, Monster, 58, 22, 5);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 18fc: random(1, 100) < Wisdom + 50, else DS:032a and sound 6; the charge is gone.
        result.ShouldBe(OutCastResult.Failed);
        session.TurnMessages[0].ShouldBe(OutText.KillIncantation + OutText.SpellFailed);
        session.TakeSounds().Take(1).ShouldBe([6]);
        Owned(session, 10).ShouldBe(0);
    }

    [Fact]
    public void FinishCast_OtherKeyAfterThePrompt_ReturnsTheChargeAndSpendsTheTurn()
    {
        // Arrange.
        var session = Start(Player(3, owned: 2));
        var prompt = session.BeginCast();
        string promptLine = session.CastLine;
        uint before = session.Turns;

        // Act.
        var result = session.FinishCast(null);

        // Assert. 18fc: DS:01e9 "Nothing" and the count goes back up.
        prompt.ShouldBe(OutCastResult.AwaitingDirection);
        promptLine.ShouldBe(OutText.CastWord + "Magic Missile" + OutText.ColonSpace);
        session.IsCasting.ShouldBeFalse();
        result.ShouldBe(OutCastResult.Nothing);
        session.CastLine.ShouldBe(OutText.CastWord + "Magic Missile" + OutText.ColonSpace + OutText.Nothing);
        Owned(session, 3).ShouldBe(2);
        before.ShouldBe(PlayerRecordFixture.Turns);
        session.Turns.ShouldBe(before + 1);
    }

    [Fact]
    public void PollWithoutKey_CastTimeout_DrawsTheRollsButShootsNothing()
    {
        // Arrange.
        byte[] record = Player(3, owned: 2);
        Word(record, Class, Cleric);
        AddObject(record, 1, Monster, 58, 22, 5);
        var session = Start(record);
        session.BeginCast();

        // Act.
        for (int i = 0; i < 3 * 1500; i++)
        {
            session.AdvanceDosTimerTick();
        }

        // Assert. b9b9 returns zero after 1,500 empty polls; 0cf3 has no zero direction, so the monster is untouched.
        session.IsAiming.ShouldBeFalse();
        session.IsCasting.ShouldBeFalse();
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
        Owned(session, 3).ShouldBe(1);
        Read(session.CaptureTransfer().Record.Bytes, ObjectCount).ShouldBe(1);
    }

    [Fact]
    public void BeginCast_PrayerBanishing_FlashesTileThirtyOneOverTheMonsterWhileSoundFivePlays()
    {
        // Arrange. 1769: a5b4(0x31) over the monster, ac0a(DS:033b), play_sound(5), a5b4(map_tile_at), remove_object.
        byte[] record = Player(0, owned: 0);
        Word(record, Seed, PassSeed);
        AddObject(record, 1, Monster, 58, 22, 5);
        var session = Start(record);

        // Act.
        var result = session.BeginCast();
        bool animating = session.IsAnimating;
        var flash = Cell(session, 10, 4);
        string[] rows = [.. session.MessageRows];
        int ticks = 0;
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
            ticks++;
        }

        // Assert.
        result.ShouldBe(OutCastResult.Banished);
        animating.ShouldBeTrue();
        flash.ShouldBe(Cell(Start(Flash()), 10, 4));
        rows.Skip(1).Take(2).ToArray().ShouldBe(["POTENTIS-LAUDIS!", OutText.MonsterRemoved]);
        ticks.ShouldBe(SoundTicks(5));
        Cell(session, 10, 4).ShouldBe(Cell(Start(Player(0, owned: 0)), 10, 4));
        Read(session.CaptureTransfer().Record.Bytes, ObjectCount).ShouldBe(0);
    }

    [Fact]
    public void BeginCast_Spell_KeepsTheIncantationOpenWhileSoundFivePlays()
    {
        // Arrange. 18fc prints the incantation with a043, plays sound 5, and only then ends the line with ac0a(DS:019b).
        byte[] record = Player(3, owned: 2);
        Word(record, Class, Cleric);
        Word(record, Intelligence, 30);
        AddObject(record, 1, Monster, 58, 22, 100);
        var session = Start(record);

        // Act.
        session.BeginCast(OutDirection.East);
        string[] casting = [.. session.MessageRows];
        for (int i = 0; i < SoundTicks(5); i++)
        {
            session.AdvanceDosTimerTick();
        }

        string[] flying = [.. session.MessageRows];

        // Assert.
        casting[3].ShouldBe(OutText.MissileIncantation);
        flying[2].ShouldBe(OutText.MissileIncantation);
        flying[3].ShouldBeEmpty();
    }

    private static byte[] Flash()
    {
        byte[] record = Player(0, owned: 0);
        AddObject(record, 1, 0x31, 58, 22, 5);
        return record;
    }

    private static byte[] Cell(OutSession session, int column, int row)
    {
        byte[] pixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.DrawView(pixels);
        byte[] cell = new byte[16 * 16];
        for (int y = 0; y < 16; y++)
        {
            pixels.AsSpan((row * 16 + y) * OutSession.ViewWidth + column * 16, 16).CopyTo(cell.AsSpan(y * 16));
        }

        return cell;
    }

    // play_sound blocks for the routine's length: the pulse loops at 4 microseconds, in 18.2 Hz timer ticks.
    private static int SoundTicks(int id) => (int)Math.Ceiling(
        OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds * 1_193_182.0 / 65_536);

    private static OutSession Start(byte[] record) =>
        OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => Grass(),
                "OUT.EXE" => Tables(),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    private static byte[] Player(int spell, int owned)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, ObjectCount, 0);
        Word(record, 0x18, 20);
        Word(record, 0x1a, 50);
        Word(record, Seed, unchecked((ushort)-(0x1eb % 999)));
        Word(record, 0x34, 57);
        Word(record, 0x36, 22);
        Word(record, 0xb4, 10);
        Word(record, 0xb8, 57);
        Word(record, 0xba, 22);
        Word(record, Sound, 1);
        Word(record, ReadiedSpell, spell);
        Word(record, SpellsOwned + 2 * spell, owned);
        return record;
    }

    private static byte[] Tables()
    {
        byte[] data = DungeonDataFixture.Create();
        Word(data, Data + 0x26de, 1);
        Word(data, Data + 0x36e8, 100);
        Word(data, Data + 0x368c, 10);
        int next = Text;
        string[] spells = ["Prayer", "Open", "Unlock", "Magic Missile", "Steal", "Ladder Down", "Ladder Up", "Blink", "Create", "Destroy", "Kill"];
        for (int i = 0; i < spells.Length; i++)
        {
            next = Put(data, 0x2910 + 2 * i, next, spells[i]);
        }

        string[] incantations = ["POTENTIS-LAUDIS!", "APERTUS!", "PECUNIA!", "VASTO!", "NUDO!", "INFERUS!", "ASCENDO!", "DUCIS-EDUCO!", "STRUXI!", "DELIO!", "INTERFICIO!"];
        for (int i = 0; i < incantations.Length; i++)
        {
            next = Put(data, 0x2b56 + 2 * i, next, incantations[i]);
        }

        string[] directions = ["", "West", "East", "North", "South"];
        for (int i = 0; i < directions.Length; i++)
        {
            next = Put(data, 0x37d4 + 2 * i, next, directions[i]);
        }

        return data;
    }

    private static int Put(byte[] data, int table, int offset, string text)
    {
        Word(data, Data + table, offset);
        byte[] bytes = Encoding.ASCII.GetBytes(text + "\0");
        bytes.CopyTo(data, Data + offset);
        return offset + bytes.Length;
    }

    private static void AddObject(byte[] record, int index, int tile, int x, int y, int hits)
    {
        int offset = FirstObject + (index - 1) * 16;
        Word(record, ObjectCount, index);
        Word(record, offset, tile);
        Word(record, offset + 4, x);
        Word(record, offset + 6, y);
        Word(record, offset + 8, hits);
    }

    private static byte[] Grass()
    {
        var map = new byte[13104];
        map.AsSpan().Fill(0x11);
        return map;
    }

    private static int Owned(OutSession session, int spell) =>
        (short)Read(session.CaptureTransfer().Record.Bytes, SpellsOwned + 2 * spell);

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    private static int Read(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
}
