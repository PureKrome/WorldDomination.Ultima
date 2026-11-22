using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutTradeTests
{
    private const int ObjectZero = 0xb4, ObjectOne = 0xc4;

    [Theory]
    [InlineData(11, 1)]
    [InlineData(12, 2)]
    [InlineData(13, 3)]
    [InlineData(14, 4)]
    [InlineData(15, 4)]
    [InlineData(16, 5)]
    public void Interact_BoardThenXit_UpdatesRecordWithoutChangingOwnership(int tile, int vehicle)
    {
        // Arrange.
        var player = InteriorDataFixture.Player(49, 40);
        Word(player, 0x96 + vehicle * 2, 1);
        Word(player, ObjectOne, tile);
        Word(player, ObjectOne + 2, 1);
        Word(player, ObjectOne + 4, 49);
        Word(player, ObjectOne + 6, 40);
        var session = Start(player, GrassMap());

        // Act.
        bool board = session.Interact('b');
        byte[] boarded = session.CaptureTransfer().Record.Bytes.ToArray();
        bool xit = session.Interact('x');
        byte[] parked = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        board.ShouldBeTrue();
        xit.ShouldBeTrue();
        Read(boarded, 0x30).ShouldBe(vehicle);
        Read(boarded, ObjectZero).ShouldBe(tile);
        Read(boarded, 0xaa).ShouldBe(0);
        Read(boarded, ObjectOne + 2).ShouldBe(1); // Inactive bytes were not cleared.
        Read(parked, 0x30).ShouldBe(0);
        Read(parked, ObjectZero).ShouldBe(10);
        Read(parked, ObjectZero + 2).ShouldBe(tile);
        Read(parked, 0xaa).ShouldBe(1);
        Read(parked, ObjectOne).ShouldBe(tile);
        Read(parked, ObjectOne + 2).ShouldBe(tile);
        Read(parked, ObjectOne + 4).ShouldBe(49);
        Read(parked, ObjectOne + 6).ShouldBe(40);
        Read(parked, 0x96 + vehicle * 2).ShouldBe(1);
    }

    [Fact]
    public void Interact_ReadyAndStats_UseOwnedIndicesWithoutSpendingInventory()
    {
        // Arrange.
        byte[] player = InteriorDataFixture.Player(49, 40);
        Word(player, 0xaa, 0);
        Word(player, 0x62, 1);
        var session = Start(player, GrassMap());

        // Act.
        Keys(session, "rw");
        var available = session.InteractionLines;
        uint pending = session.Turns;
        bool idle = session.PollWithoutKey();
        Keys(session, "Bz");
        var stats = session.InteractionLines;
        var dagger = session.CaptureTransfer().Record.Bytes.ToArray();
        Keys(session, " rwc");
        var unowned = session.CaptureTransfer().Record.Bytes.ToArray();
        Keys(session, "RWA");
        var hands = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        pending.ShouldBe(PlayerRecordFixture.Turns);
        idle.ShouldBeFalse();
        available.ShouldBe(["A) QA Hands", "B) QA Dagger"]);
        stats.ShouldContain("*QA Dagger: 1");
        Read(dagger, 0x2a).ShouldBe(1);
        Read(unowned, 0x2a).ShouldBe(1);
        Read(hands, 0x2a).ShouldBe(0);
        Read(hands, 0x60).ShouldBe(-1);
        Read(hands, 0x62).ShouldBe(1);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 4);
    }

    [Fact]
    public void Interact_TransportPurchase_ConsumesVisitTerrainAndParksAtFirstMatch()
    {
        // Arrange.
        var player = InteriorDataFixture.Player(39, 39);
        Word(player, 0x22, 25);
        Word(player, 0x24, 500);
        Word(player, 0xaa, 0);
        var map = GrassMap();
        map[38 * 84 + 19] = 0x21;
        var session = Start(player, map, 0x3e);

        // Act.
        _ = session.Enter();
        Keys(session, "TBA TBB ");
        var bought = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        Read(bought, 0x24).ShouldBe(500 - 35 - 140);
        Read(bought, 0x98).ShouldBe(1);
        Read(bought, 0x9a).ShouldBe(1);
        Read(bought, 0x30).ShouldBe(0);
        Read(bought, 0xaa).ShouldBe(2);
        Read(bought, ObjectOne).ShouldBe(11);
        Read(bought, ObjectOne + 2).ShouldBe(2);
        Read(bought, ObjectOne + 4).ShouldBe(38);
        Read(bought, ObjectOne + 6).ShouldBe(38);
        Read(bought, ObjectOne + 16).ShouldBe(12);
        Read(bought, ObjectOne + 18).ShouldBe(1);
        Read(bought, ObjectOne + 20).ShouldBe(39);
        Read(bought, ObjectOne + 22).ShouldBe(38);
    }

    [Fact]
    public void Interact_WeaponPurchaseThenSale_UsesSharedInventoryAndUnreadiesSoldItem()
    {
        // Arrange.
        var player = InteriorDataFixture.Player(39, 39);
        Word(player, 0x1e, 24);
        Word(player, 0x22, 25);
        Word(player, 0x24, 500);
        Word(player, 0xaa, 0);
        var session = Start(player, GrassMap(), 0x3a);

        // Act.
        _ = session.Enter();
        Keys(session, "TBC RWC");
        var bought = session.CaptureTransfer().Record.Bytes.ToArray();
        Keys(session, "TSC ");
        var sold = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        Read(bought, 0x24).ShouldBe(492);
        Read(bought, 0x64).ShouldBe(1);
        Read(bought, 0x2a).ShouldBe(2);
        Read(sold, 0x24).ShouldBe(494);
        Read(sold, 0x64).ShouldBe(0);
        Read(sold, 0x2a).ShouldBe(0);
    }

    private static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    private static byte[] GrassMap()
    {
        var map = new byte[168 * 156 / 2];
        Array.Fill(map, (byte)0x11);
        return map;
    }

    private static OutSession Start(
        byte[] player,
        byte[] map,
        byte counter = 0)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(2 * 38 + 19) * 18 + 17] = counter;
        return OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "OUT.EXE" => TownExecutable(),
                "MAP.BIN" => map,
                "TCD.BIN" => layouts,
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
    }

    internal static byte[] TownExecutable()
    {
        const int data = 0xd680;
        var executable = InteriorDataFixture.Executable(
            9,
            39,
            39,
            2);
        executable.AsSpan(data + 0x31dc + 2 * 15 * 8, 15 * 8).Fill(0xff);
        "QA Hands\0QA Dagger\0"u8.CopyTo(executable.AsSpan(data + 0x3740));
        Word(executable, data + 0x277e, 0x3740);
        Word(executable, data + 0x2780, 0x3749);
        return executable;
    }

    private static int Read(byte[] bytes, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(offset));

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
