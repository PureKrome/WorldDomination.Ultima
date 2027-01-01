namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class CampaignFixture
{
    internal const int Quest1 = 0x3c, FirstGem = 0x4c, Vehicles = 0x96;

    internal static OutHandoff Handoff => new(VideoAdapter.Ega, 2);

    internal static DungeonCommandResult KillAhead(OutSession session, DungeonRun run, int type)
    {
        var target = (run.Position.X, run.Position.Y + 1);
        run.Grid[target.Item1, target.Item2] = DungeonCell.Open;
        run.Grid.SetMonster(target, type);
        run.Grid.SetHits(target, 1);
        return session.NavigateDungeon(DungeonCommand.Attack);
    }

    internal static void SetLadder(DungeonRun run, DungeonCell cell) =>
        run.Grid[run.Position.X, run.Position.Y] = cell;

    internal static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            while (session.IsAnimating)
            {
                _ = session.AdvanceDosTimerTick(); // The ac2b wait of 4bd6 or 7738 ends before the key is read.
            }

            _ = session.Interact(key);
        }
    }

    internal static void Walk(OutSession session, OutDirection direction, int count)
    {
        for (int step = 0; step < count; step++)
        {
            _ = session.Move(direction);
        }
    }

    internal static OutSession Start(byte[] player, byte[]? layout = null, bool woods = false) =>
        OutSession.Start(
            Handoff,
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "TCD.BIN" => layout ?? throw new FileNotFoundException(file),
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                "MAP.BIN" => Map(woods),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    internal static byte[] Map(bool woods)
    {
        var map = new byte[OutMap.FileSize];
        Array.Fill(map, woods ? (byte)0x22 : (byte)0x11);
        return map;
    }

    internal static byte[] Player((byte X, byte Y) point) => Player(point.X, point.Y);

    internal static byte[] Player(byte x, byte y)
    {
        byte[] player = InteriorDataFixture.Player(x, y);
        Word(player, 0x18, 10);
        Word(player, 0x1a, 99);
        Word(player, 0xaa, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), 0);
        return player;
    }

    // The castle tests run with an empty actor table unless they place their own actors.
    internal static OutEnterResult EnterCastle(OutSession session)
    {
        var result = session.Enter();
        InteriorDataFixture.ClearActors(session);
        return result;
    }

    // The jester with the key in front of the entry, and the princess in the west cell of the jail.
    internal static void EnterJail(OutSession session)
    {
        _ = EnterCastle(session);
        InteriorDataFixture.Actor(session, 0, 0x13, 0, 8);
        InteriorDataFixture.Actor(session, 1, 0x16, 35, 13);
    }

    internal static byte[] Layout(int location)
    {
        var layout = new byte[10 * 38 * 18];
        int index = (location - 1) % 2 * 38 * 18;
        layout[index + 9] = 1;
        layout[index + 18 + 9] = 0x3e;
        layout[index + 36 + 9] = 0x39;
        return layout;
    }

    internal static byte[] Jail()
    {
        var layout = new byte[10 * 38 * 18];
        for (int y = 9; y <= 15; y++)
        {
            layout[y] = 1;
        }

        for (int x = 0; x <= 35; x++)
        {
            layout[x * 18 + 15] = 1;
        }

        layout[31 * 18 + 15] = 0x3c;
        layout[35 * 18 + 15] = 0x3d;
        layout[35 * 18 + 13] = 1;
        return layout;
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    internal static int Read(OutSession session, int offset) => Read(session.CaptureTransfer().Record, offset);

    internal static int Read(PlayerRecord record, int offset) => BinaryPrimitives.ReadInt16LittleEndian(record.Bytes[offset..]);
}
