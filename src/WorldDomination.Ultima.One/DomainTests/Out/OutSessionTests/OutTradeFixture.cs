namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OutTradeFixture
{
    internal const int ObjectZero = 0xb4, ObjectOne = 0xc4;

    // Town 9 (layout 2) stands at (126,36) in the DS:18c8/191c table.
    internal const int Town = 9, TownX = 126, TownY = 36;

    internal static void AssertDeparture(
        OutSpaceDeparture departure,
        uint boardingTurn,
        int parkedCount)
    {
        departure.Transfer.Handoff.ShouldBe(new OutHandoff(VideoAdapter.Ega, 2));
        var record = departure.Transfer.Record.Bytes;
        BinaryPrimitives.ReadUInt32LittleEndian(record[0xac..]).ShouldBe(boardingTurn);
        Read(record, 0x24).ShouldBe(668); // Leaves at least the later 500-coin docking fee.
        Read(record, 0x2e).ShouldBe(4); // Readied vacuum suit.
        Read(record, 0x30).ShouldBe(6);
        Read(record, 0xa2).ShouldBe(1);
        Read(record, 0xaa).ShouldBe(parkedCount);
        Read(record, 0xb0).ShouldBe(1000);
        Read(record, 0xb2).ShouldBe(1000);
        Read(record, ObjectZero).ShouldBe(17);
        Read(record, ObjectZero + 4).ShouldBe(TownX - 1);
        Read(record, ObjectZero + 6).ShouldBe(TownY - 1);
    }

    internal static byte[] ShuttleBuyer(
        uint turns,
        int coins,
        int parkedCount)
    {
        byte[] player = InteriorDataFixture.Player(Town);
        Word(player, 0x22, 25);
        Word(player, 0x24, coins);
        Word(player, 0xaa, parkedCount);
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), turns);
        Word(player, 0xb0, 123);
        Word(player, 0xb2, 456);
        for (int i = 0; i < parkedCount; i++)
        {
            int offset = ObjectOne + i * 16;
            Word(player, offset, 11);
            Word(player, offset + 2, 1);
            Word(player, offset + 4, 70 + i);
            Word(player, offset + 6, 70);
        }

        return player;
    }

    internal static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    internal static byte[] GrassMap()
    {
        var map = new byte[168 * 156 / 2];
        Array.Fill(map, (byte)0x11);
        return map;
    }

    internal static OutSession Start(
        byte[] player,
        byte[] map,
        byte counter = 0,
        byte northCounter = 0x3f)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(2 * 38 + 19) * 18 + 17] = counter;
        layouts[(2 * 38 + 19) * 18 + 16] = northCounter;
        return OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "MAP.BIN" => map,
                "TCD.BIN" => layouts,
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
    }

    internal static int Read(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(bytes[offset..]);

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
