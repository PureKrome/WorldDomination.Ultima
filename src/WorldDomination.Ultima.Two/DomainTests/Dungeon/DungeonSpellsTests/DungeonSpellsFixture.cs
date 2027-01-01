namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonSpellsTests;

internal static class DungeonSpellsFixture
{
    internal const int Experience = 0x20;

    internal const int Readied = 0x2d;

    internal const int Wand = 0xa1;

    internal static DungeonWorld Ready(DungeonWorld world, int spell)
    {
        world.Record[Wand] = 1;
        world.Record[Readied] = (byte)spell;
        world.Record[TalkOffsets.Spells + spell] = 2;
        return world;
    }

    internal static DungeonSpellResult Cast(DungeonWorld world, params byte[] random) => DungeonSpells.Cast(world.State, new QueueRandom(random));
}
