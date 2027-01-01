namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class DungeonKillSpellLineFixture
{
    internal const int ReadiedSpell = 0x2c, SpellsOwned = 0x80, MagicMissile = 3, KillSpell = 10;

    internal static OutSession Arrange(int spell)
    {
        byte[] record = DungeonDataFixture.Player();
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(ReadiedSpell), (ushort)spell);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(SpellsOwned + (2 * spell)), 5);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);
        session.EnterDungeon();
        DungeonDataFixture.MonsterAhead(session, 0, 1);
        return session;
    }
}
