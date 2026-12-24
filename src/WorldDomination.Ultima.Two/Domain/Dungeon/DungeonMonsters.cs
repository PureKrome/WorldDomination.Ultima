using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>The arrays of the monster block in a tower or dungeon, and the kill that <c>A</c>ttack and the spells share (<c>2ed1-2f61</c>).</summary>
internal static class DungeonMonsters
{
    public const int X = 0;
    public const int Y = 1;
    public const int Health = 2;
    public const int Kind = 3;
    public const int Level = 4;

    private const byte TerrainMask = 0xf0;
    private const byte GoldMask = 0x17;
    private const byte ExperienceMask = 0x07;

    /// <summary>Removes the monster in <paramref name="slot"/> (which is on the player's level) and pays the reward. Its x and y stay in the slot.</summary>
    public static CombatEvent Kill(OverworldState state, int slot, IRandomByte random)
    {
        MonsterBlock monsters = state.Monsters;
        byte kind = monsters[Kind, slot];
        monsters[Health, slot] = 0;
        monsters[Kind, slot] = 0;
        monsters[Level, slot] = 0;

        DungeonMap cells = DungeonState.Cells(state);
        byte x = monsters[X, slot];
        byte y = monsters[Y, slot];
        cells.SetCell(state.DungeonLevel, x, y, (byte)(cells.CellAt(state.DungeonLevel, x, y) & TerrainMask));

        // 2f14-2f5e: unlike the world map the experience is random and 7, with no added 1, so it can be 0.
        byte gold = (byte)((random.Next() & GoldMask) | 1);
        byte experience = (byte)(random.Next() & ExperienceMask);
        PlayerAttack.AddReward(state.PlayerBytes, gold, experience);
        return new CombatEvent(CombatEventKind.MonsterKilled, slot, kind, gold, experience);
    }
}
