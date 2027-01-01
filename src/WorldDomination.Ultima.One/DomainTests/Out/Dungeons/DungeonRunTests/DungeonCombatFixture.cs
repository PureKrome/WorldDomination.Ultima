namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

internal static class DungeonCombatFixture
{
    internal const int Ranger = 0;

    internal static void OpenColumn(DungeonRun run)
    {
        for (int y = 2; y <= 6; y++)
        {
            run.Grid[1, y] = DungeonCell.Open;
        }
    }

    internal static DungeonRun CreateRun(DungeonRandom random) => new(
        (0, 1),
        PlayerRecordFixture.Seed,
        DungeonDataFixture.Clock,
        random);

    internal static OutRecord RecordWithStats(
        int strength = 30,
        int agility = 50,
        int characterClass = 0)
    {
        var bytes = PlayerRecordFixture.Create();
        Word(bytes, 0x12, characterClass);
        Word(bytes, 0x18, strength);
        Word(bytes, 0x1a, agility);
        Word(bytes, 0x22, 30);
        return new OutRecord(new PlayerRecord(bytes), "synthetic");
    }

    internal static void ReadySpell(OutRecord record, int spell)
    {
        record.Inventory.SetReadied(OutItemKind.Spell, spell);
        record.Inventory.ChangeOwned(
            OutItemKind.Spell,
            spell,
            1);
    }

    internal static void Word(
        byte[] bytes,
        int offset,
        int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
