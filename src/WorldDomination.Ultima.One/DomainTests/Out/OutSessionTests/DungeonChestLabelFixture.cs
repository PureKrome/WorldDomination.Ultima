namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class DungeonChestLabelFixture
{
    internal const int CoinsOffset = 0x24, Thief = 2;

    internal static OutSession Arrange(Action<DungeonRun> prepare)
    {
        byte[] record = DungeonDataFixture.Player();
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(CoinsOffset), 9999);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);
        session.EnterDungeon();
        var run = DungeonDataFixture.MonsterAhead(session, 0, 1);
        run.Grid[1, 3] = DungeonCell.Open;
        for (int x = 0; x < 11; x++)
        {
            for (int y = 0; y < 11; y++)
            {
                run.Grid.SetItem((x, y), 0);
            }
        }

        prepare(run);
        return session;
    }
}
