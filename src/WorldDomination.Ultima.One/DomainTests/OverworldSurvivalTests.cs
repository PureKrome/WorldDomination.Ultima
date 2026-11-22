using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OverworldSurvivalTests
{
    private const int Data = 0xd680;
    private const int FirstObject = 0xc4, ObjectStride = 16;
    private const uint StartingTurns = PlayerRecordFixture.Turns;

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    public void Pass_AfterReload_UsesVehicleCounterNotSavedTurns(int vehicle, int cadence)
    {
        // Arrange.
        var record = Player(vehicle);
        var session = Start(record);

        // Act.
        for (int i = 0; i < cadence - 1; i++)
        {
            session.Pass().ShouldBeTrue();
        }

        int before = session.Food;
        var reloaded = Start(session.CaptureTransfer().Record.Bytes.ToArray());
        session.Pass().ShouldBeTrue();
        reloaded.Pass().ShouldBeTrue();

        // Assert.
        before.ShouldBe(200);
        session.Food.ShouldBe(199);
        reloaded.Food.ShouldBe(200);
        session.Turns.ShouldBe(StartingTurns + (uint)cadence);
    }

    [Fact]
    public void AdvanceDosTimerTick_EmptyInput_CountsPollsAndSpaceResetsThem()
    {
        // Arrange.
        var session = Start(Player());
        const int beforePass = 3 * 1500 - 1;

        // Act.
        Advance(session, beforePass);
        uint before = session.Turns;
        session.AdvanceDosTimerTick();
        uint after = session.Turns;
        session.PollWithoutKey();
        session.Pass().ShouldBeTrue();
        Advance(session, beforePass);

        // Assert.
        before.ShouldBe(StartingTurns);
        after.ShouldBe(StartingTurns + 1);
        session.Turns.ShouldBe(StartingTurns + 2);
        session.Food.ShouldBe(199);
    }

    [Fact]
    public void Move_EnemyTwoTilesAway_UsesCommittedPositionForSameTurnAttack()
    {
        // Arrange.
        byte[] record = Player();
        AddObject(record, 1, 19, 59, 22, 10);
        byte[] map = Grass();
        map[21 * 84 + 28] = 0x13; // Mountain immediately north of (57,22).
        var session = Start(record, map);

        // Act.
        var blocked = session.Move(OutDirection.North);
        int beforeMove = session.HitPoints;
        var withFreshSeed = Start(record, map);
        var moved = withFreshSeed.Move(OutDirection.East);

        // Assert.
        blocked.ShouldBe(OutMoveResult.Mountains);
        beforeMove.ShouldBe(150);
        session.Turns.ShouldBe(StartingTurns + 1);
        moved.ShouldBe(OutMoveResult.Moved);
        withFreshSeed.Position.ShouldBe((58, 22));
        withFreshSeed.HitPoints.ShouldBe(130);
        withFreshSeed.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void Pass_SpawnAndAttackVectors_RunsSpawnBeforeActorsAndAttacksInReverse()
    {
        // Arrange.
        byte[] data = Tables();
        Word(data, Data + 0x16cc, 79);
        Word(data, Data + 0x3698 + 2 * 7, 6);
        byte[] map = Grass();
        map[28 * 84 + 23] = 0x22;
        var spawning = Start(Player(), map, data);
        byte[] record = Player();
        AddObject(record, 1, 19, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var fighting = Start(record);

        // Act.
        spawning.Pass();
        var bytes = spawning.CaptureTransfer().Record.Bytes;
        fighting.Pass();

        // Assert.
        // Draws from seed zero: chance 78, discarded 7, type 7, offsets -11/+6,
        // then a successful move (roll 5) on the first horizontal axis preference.
        Read(bytes, 0xaa).ShouldBe(1);
        Read(bytes, FirstObject).ShouldBe(33);
        Read(bytes, FirstObject + 2).ShouldBe(2);
        Read(bytes, FirstObject + 4).ShouldBe(47);
        Read(bytes, FirstObject + 6).ShouldBe(28);
        Read(bytes, FirstObject + 8).ShouldBe(62);
        fighting.HitPoints.ShouldBe(144); // Reverse queue: 4 for tile 25, then 2 for tile 19.
    }

    [Fact]
    public void FinishAttack_AdjacentKill_DrawsCoinsBeforeXpAndLeavesStaleTail()
    {
        // Arrange.
        byte[] record = Player();
        AddObject(record, 1, 19, 58, 22, 10);
        AddObject(record, 2, 11, 59, 22, 0);
        record[FirstObject + ObjectStride + 15] = 0xa5;
        var session = Start(record);

        // Act.
        var aiming = session.BeginAttack();
        uint turnBeforeDirection = session.Turns;
        var result = session.FinishAttack(OutDirection.East);
        var bytes = session.CaptureTransfer().Record.Bytes;

        // Assert.
        aiming.ShouldBe(OutAttackResult.AwaitingDirection);
        turnBeforeDirection.ShouldBe(StartingTurns);
        result.ShouldBe(OutAttackResult.Killed);
        session.Turns.ShouldBe(StartingTurns + 1);
        session.Coins.ShouldBe(35);
        session.Experience.ShouldBe(22);
        session.HitPoints.ShouldBe(150);
        Read(bytes, 0xaa).ShouldBe(1);
        bytes.Slice(FirstObject, ObjectStride).ToArray().ShouldBe(
            record.AsSpan(FirstObject + ObjectStride, ObjectStride).ToArray());
        bytes[FirstObject + ObjectStride + 15].ShouldBe((byte)0xa5);
    }

    [Fact]
    public void AdvanceDosTimerTick_Starvation_BlocksSaveThenRestoresVerifiedVitalsAndLocation()
    {
        // Arrange.
        byte[] record = Player(vehicle: 1);
        Word(record, 0x28, 1);
        Word(record, 0x24, 45);
        Word(record, 0x98, 2);
        Word(record, 0x62, 3);
        AddObject(record, 1, 48, 57, 24, 10); // Not scheduled, but removed by death's continent sweep.
        var session = Start(record);

        // Act.
        session.Pass();
        session.Pass();
        session.Pass();
        string? save = session.Save();
        uint deathTurn = session.Turns;
        var dead = (session.IsDead, session.HitPoints, session.Food, session.Coins);
        Advance(session, 277);
        bool notYet = session.IsDead;
        session.AdvanceDosTimerTick();
        var bytes = session.CaptureTransfer().Record.Bytes;

        // Assert.
        dead.ShouldBe((true, 0, 0, 0));
        save.ShouldBe("The death sequence is still in progress.");
        deathTurn.ShouldBe(StartingTurns + 3);
        notYet.ShouldBeTrue();
        session.IsDead.ShouldBeFalse();
        session.Turns.ShouldBe(deathTurn);
        (session.HitPoints, session.Food, session.Coins).ShouldBe((99, 99, 0));
        session.Position.ShouldBe((63, 13)); // After three spawn checks: random(3,23) returns 19 then 4.
        Read(bytes, 0x30).ShouldBe(0);
        Read(bytes, 0x98).ShouldBe(1);
        Read(bytes, 0x62).ShouldBe(0);
        Read(bytes, 0xaa).ShouldBe(0);
    }

    private static void Advance(OutSession session, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            session.AdvanceDosTimerTick();
        }
    }

    private static OutSession Start(byte[] record, byte[]? map = null, byte[]? tables = null) =>
        OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => map ?? Grass(),
                "OUT.EXE" => tables ?? Tables(),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    private static byte[] Player(int vehicle = 0)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0xaa, 0);
        Word(record, 0x18, 20);
        Word(record, 0x1a, 50);
        Word(record, 0x30, vehicle);
        Word(record, 0x32, unchecked((ushort)-(0x1eb % 999)));
        Word(record, 0x34, 57);
        Word(record, 0x36, 22);
        Word(record, 0xb4, 10 + vehicle);
        Word(record, 0xb8, 57);
        Word(record, 0xba, 22);
        return record;
    }

    private static byte[] Tables()
    {
        byte[] data = DungeonDataFixture.Create();
        Word(data, Data + 0x26de, 1);
        Word(data, Data + 0x36e8, 100);
        Word(data, Data + 0x368c, 10);
        Word(data, Data + 0x368c + 2 * 3, 3);
        return data;
    }

    private static void AddObject(
        byte[] record,
        int index,
        int tile,
        int x,
        int y,
        int hits)
    {
        int offset = FirstObject + (index - 1) * ObjectStride;
        Word(record, 0xaa, index);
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

    private static void Word(byte[] record, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), (ushort)value);

    private static int Read(ReadOnlySpan<byte> record, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(record[offset..]);
}
