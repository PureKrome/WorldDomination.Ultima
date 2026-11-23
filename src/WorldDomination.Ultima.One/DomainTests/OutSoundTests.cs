using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Out.Sound;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutSoundTests
{
    [Theory]
    [InlineData(0, 16, 16000)]
    [InlineData(1, 48, 48 * 0x163)]
    [InlineData(4, 8, 0x83 + 0x88 + 0x8d + 0x92 + 0x97 + 0x9c + 0xa1 + 0xa6)]
    public void Pulses_SimpleRoutines_MatchTheDosLoops(int id, int pulseCount, int totalLoops)
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(id);

        // Assert.
        pulses.Count.ShouldBeLessThanOrEqualTo(pulseCount);
        pulses.Sum(pulse => pulse.Loops).ShouldBe(totalLoops);
    }

    [Fact]
    public void Pulses_RisingRoutine_ShrinksFromOneSixtyToOne()
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(6);

        // Assert.
        pulses.Count.ShouldBe(159);
        pulses[0].ShouldBe(new(false, 0xa0 + 0x9f));
        pulses.Sum(pulse => pulse.Loops).ShouldBe(0xa0 * 0xa1 / 2);
    }

    [Fact]
    public void Pulses_FallingRoutine_GrowsToTwoHundredFiftyOneLoops()
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(8);

        // Assert.
        pulses[0].Loops.ShouldBe(5);
        pulses.Sum(pulse => pulse.Loops).ShouldBe(Enumerable.Range(1, 0xfb).Sum(bl => 256 - bl));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    public void Pulses_WarbleRoutines_HaveLoopsAndEndSilent(int id)
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(id);

        // Assert.
        pulses.Count.ShouldBeGreaterThan(100);
        pulses.ShouldAllBe(pulse => pulse.Loops > 0);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10)]
    public void Pulses_UnknownId_IsSilent(int id)
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(id);

        // Assert.
        pulses.ShouldBeEmpty();
    }

    [Fact]
    public void LoopSeconds_SteamDosboxCycles_IsFourMicroseconds()
    {
        // Arrange.
        // Act.
        double seconds = OutSounds.LoopSeconds;

        // Assert.
        seconds.ShouldBe(4e-6, 1e-12);
    }

    [Fact]
    public void ToggleSound_Command_FlipsTheRecordFlagAndCountsATurn()
    {
        // Arrange.
        var session = Start(soundOn: true);
        uint turns = session.Turns;

        // Act.
        bool? off = session.ToggleSound();
        bool? on = session.ToggleSound();

        // Assert.
        off.ShouldBe(false);
        on.ShouldBe(true);
        session.SoundEnabled.ShouldBeTrue();
        session.Turns.ShouldBe(turns + 2);
    }

    [Fact]
    public void Move_BlockedWithSoundOn_QueuesSoundZeroOnce()
    {
        // Arrange.
        var map = Grass();
        map[30 * 84 + 10] = 0x10; // Water east of the player.
        var session = Start(soundOn: true, map: map);

        // Act.
        session.Move(OutDirection.East);
        var first = session.TakeSounds();
        var second = session.TakeSounds();

        // Assert.
        first.ShouldBe([0]);
        second.ShouldBeEmpty();
    }

    [Fact]
    public void Move_OnFootWithSoundOn_QueuesSoundFour()
    {
        // Arrange.
        var session = Start(soundOn: true);

        // Act.
        session.Move(OutDirection.East);

        // Assert.
        session.TakeSounds().ShouldBe([4]);
    }

    [Fact]
    public void Move_RaftWithSoundOn_IsSilent()
    {
        // Arrange.
        var map = Grass();
        map[30 * 84 + 10] = 0x10;
        var session = Start(soundOn: true, map: map, vehicle: 3);

        // Act.
        session.Move(OutDirection.East);

        // Assert.
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Move_WithSoundOff_QueuesNothing()
    {
        // Arrange.
        var session = Start(soundOn: false);

        // Act.
        session.Move(OutDirection.East);
        session.UnknownKey('?');

        // Assert.
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void UnknownKey_WithSoundOn_QueuesSoundOne()
    {
        // Arrange.
        var session = Start(soundOn: true);

        // Act.
        session.UnknownKey('?');

        // Assert.
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void NavigateDungeon_BlockedWithSoundOn_QueuesSoundZero()
    {
        // Arrange. Same observed DOS vector as the dungeon navigation tests: a wall lies north.
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0x32, 0);
        Word(record, 0x34, 48);
        Word(record, 0x36, 11);
        Word(record, 0x38, 1);
        Word(record, 0xb8, 48);
        Word(record, 0xba, 11);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "OUT.EXE" => DungeonDataFixture.Create(49, 48, 11),
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        session.NavigateDungeon(DungeonCommand.TurnAround);
        session.TakeSounds();

        // Act.
        var step = session.NavigateDungeon(DungeonCommand.Forward);

        // Assert.
        step.ShouldBe(DungeonCommandResult.Blocked);
        session.TakeSounds().ShouldBe([0]);
    }

    [Fact]
    public void NavigateDungeon_AttackWithRangelessWeapon_RefusesWithTheDosLineAndSoundOne()
    {
        // Arrange. 10c2: "Attack with " + the DS:2804 name + "?" and sound 1 when the weapon has no range.
        var session = StartDungeon(
            record => Word(record, 0x2a, 1),
            exe =>
            {
                const int Data = 0xd680, Name = 0x3790;
                Word(exe, Data + 0x2804 + 2, Name);
                "dagger"u8.CopyTo(exe.AsSpan(Data + Name));
            });
        session.TakeSounds();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.CannotAttack);
        session.AttackRefusal.ShouldBe(OutMessageFixture.Text(0x228) + "dagger" + OutMessageFixture.Text(0x235));
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void NavigateDungeon_ClimbSidewaysOnALadder_PrintsTheFaceLadderLineOnItsOwnRow()
    {
        // Arrange. 581a: "K-Limb", then DS:0cea on the next line, then sound 1.
        var session = StartDungeon(_ => { });
        var run = session.ActiveDungeon.ShouldNotBeNull();
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderUp;
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.TakeSounds();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Climb);

        // Assert.
        result.ShouldBe(DungeonCommandResult.FaceLadder);
        session.TurnMessages.ShouldContain(OutMessageFixture.Text(0xcea));
        session.TakeSounds().ShouldBe([1]);
    }

    private static OutSession StartDungeon(Action<byte[]> patch, Action<byte[]>? patchExe = null)
    {
        byte[] exe = DungeonDataFixture.Create(49, 48, 11);
        patchExe?.Invoke(exe);
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0x32, 0);
        Word(record, 0x34, 48);
        Word(record, 0x36, 11);
        Word(record, 0x38, 1);
        Word(record, 0xb8, 48);
        Word(record, 0xba, 11);
        patch(record);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "OUT.EXE" => exe,
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        return session;
    }

    [Fact]
    public void ToggleSound_WhileDead_DoesNothing()
    {
        // Arrange. Zero food kills the player after the first command.
        var session = Start(soundOn: false, food: 0);
        session.UnknownKey('?');
        session.IsDead.ShouldBeTrue();

        // Act.
        var result = session.ToggleSound();

        // Assert.
        result.ShouldBeNull();
        session.SoundEnabled.ShouldBeFalse();
    }

    private static OutSession Start(bool soundOn, byte[]? map = null, int vehicle = 0, int food = 80) =>
        OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => Player(soundOn, vehicle, food),
            "MAP.BIN" => map ?? Grass(),
            "OUT.EXE" => DungeonDataFixture.Create(),
            _ => new byte[6656]
        });

    private static byte[] Player(bool soundOn, int vehicle, int food = 80)
    {
        var record = new byte[820];
        "Scout"u8.CopyTo(record);
        Word(record, 0x16, 500);
        Word(record, 0x28, food);
        Word(record, 0x30, vehicle);
        Word(record, 0x34, 20);
        Word(record, 0x36, 30);
        Word(record, 0x38, soundOn ? 1 : 0);
        Word(record, 0xaa, 0);
        Word(record, 0xb4, 10 + vehicle);
        Word(record, 0xb4 + 4, 20);
        Word(record, 0xb4 + 6, 30);
        return record;
    }

    private static void Word(byte[] record, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), (ushort)value);

    private static byte[] Grass()
    {
        var map = new byte[13104];
        Array.Fill(map, (byte)0x11);
        return map;
    }
}
