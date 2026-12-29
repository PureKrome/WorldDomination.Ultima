using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The tower and dungeon branch of <c>A</c>ttack (<c>2e16-2f61</c>): the swing goes at the cell the player faces. There is no direction key, and no test of the
/// paralysis countdown <c>[26c]</c> (<c>2b9b</c> branches before <c>2ba6</c>). Texts and sounds are the host's. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public static class DungeonAttack
{
    private const byte MonsterMask = 0x07;
    private const int AgilityOffset = 0x16;

    /// <summary>Attacks the monster ahead. The turn that follows is <see cref="DungeonTurn"/>.</summary>
    public static CombatStep Attack(OverworldState state, IRandomByte random)
    {
        DungeonState.ThrowIfNotInside(state);
        ArgumentNullException.ThrowIfNull(random);

        byte x = (byte)(state.X + state.FacingX);
        byte y = (byte)(state.Y + state.FacingY);
        int slot = (DungeonState.Cells(state).CellAt(state.DungeonLevel, x, y) & MonsterMask) == 0 ? -1 : FindSwingSlot(state, x, y);

        // 2e7d-2e8a: no random byte is drawn unless a slot was found.
        if (slot < 0 || (random.Next() >> 1) >= state.PlayerBytes[AgilityOffset])
        {
            return new CombatStep([new CombatEvent(CombatEventKind.PlayerMissed)]);
        }

        byte damage = PlayerAttack.SwingDamage(state.PlayerBytes);
        byte health = state.Monsters[DungeonMonsters.Health, slot];
        if (health >= damage)
        {
            state.Monsters[DungeonMonsters.Health, slot] = (byte)(health - damage);
            return new CombatStep([new CombatEvent(CombatEventKind.MonsterHit, slot, state.Monsters[DungeonMonsters.Kind, slot])]);
        }

        return new CombatStep([DungeonMonsters.Kill(state, slot, random)]);
    }

    // 2e3d-2e7a. After a mismatch the original goes on only while the byte it last compared (OR AL,AL at 2e76) is not 0, so a slot holding a 0 there ends the search.
    // Below slot 0 it would read outside the monster block; the port stops there (difference D34). -1 means not found.
    private static int FindSwingSlot(OverworldState state, byte x, byte y)
    {
        for (int slot = MonsterBlock.SlotCount - 1; slot >= 0; slot--)
        {
            byte compared = state.Monsters[DungeonMonsters.X, slot];
            if (compared == x)
            {
                compared = state.Monsters[DungeonMonsters.Y, slot];
                if (compared == y)
                {
                    compared = state.Monsters[DungeonMonsters.Level, slot];
                    if (compared == state.DungeonLevel)
                    {
                        return slot;
                    }
                }
            }

            if (compared == 0)
            {
                break;
            }
        }

        return -1;
    }
}
