namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class CommandZoneFixture
{
    internal const int Location = 9;

    internal const byte Grass = 0x11, Water = 0x00, Woods = 0x22;

    internal const int Overworld = 0, Town = 1, Dungeon = 3;

    internal static OutSession Start(
        int zone,
        byte fill = Grass,
        bool onTown = false,
        bool enter = true,
        byte[]? player = null)
    {
        // Town 9 and dungeon 49 at their DS:18c8/191c coordinates; (49,40) on the first continent is no location.
        bool dungeon = zone == Dungeon;
        bool town = zone == Town || onTown;
        var (x, y) = dungeon ? InteriorDataFixture.At(49) : town ? InteriorDataFixture.At(Location) : ((byte)49, (byte)40);
        byte[] record = player ?? InteriorDataFixture.Player(x, y);
        Word(record, 0x38, 1);
        Word(record, 0x16, 9999);
        byte[] map = new byte[168 * 156 / 2];
        Array.Fill(map, fill);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => map,
                "TCD.BIN" => InteriorDataFixture.Layouts(),
                "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
                _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
            },
            DungeonDataFixture.Clock);
        if (enter && zone != Overworld)
        {
            session.Enter().ShouldBeOfType<OutEnterResult.Entered>();
            if (town)
            {
                InteriorDataFixture.ClearActors(session);
            }
        }

        return session;
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);
}
