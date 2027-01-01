namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonAttackTests;

internal static class DungeonAttackFixture
{
    internal const int Strength = 0x15;

    internal const int Agility = 0x16;

    internal const int Experience = 0x20;

    internal const int Gold = 0x22;

    internal const int Weapon = 0x2b;

    // Agility 0x40, strength 0x20 and weapon 1: a swing does (8 + 0x20) / 4 = 10 damage.
    internal static DungeonWorld Armed(byte level = 0)
    {
        var world = new DungeonWorld(level);
        world.Record[Agility] = 0x40;
        world.Record[Strength] = 0x20;
        world.Record[Weapon] = 1;

        // As after a turn: the spawn has written a position and a level into every slot, so the search does not end at an untouched one.
        for (int slot = 1; slot < 32; slot++)
        {
            world.State.Monsters[0, slot] = 15;
            world.State.Monsters[1, slot] = 15;
            world.State.Monsters[4, slot] = (byte)(slot >> 1);
        }

        return world;
    }
}
