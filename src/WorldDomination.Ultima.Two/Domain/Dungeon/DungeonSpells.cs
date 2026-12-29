using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Spells;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// C)ast in a tower or dungeon: the nine spells at <c>31e2-3309</c>, after the tests and the charge that are common to every map (<see cref="SpellCasting"/>). The sounds
/// (<c>5fc3</c>, <c>5e83</c>) and texts are the host's. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public static class DungeonSpells
{
    private const byte TowerMap = 4;
    private const byte LightTurns = 0x96;
    private const byte CellCoordinateMask = 0x0f;
    private const byte WallBit = 0x80;
    private const byte PrayerFails = 0x80;
    private const byte MissileBase = 0x1e;
    private const int ExperienceOffset = 0x20;

    /// <summary>Casts the readied spell.</summary>
    public static DungeonSpellResult Cast(OverworldState state, IRandomByte random, OriginalBugs? bugs = null)
    {
        DungeonState.ThrowIfNotInside(state);
        ArgumentNullException.ThrowIfNull(random);

        switch (SpellCasting.TakeCharge(state))
        {
            case SpellCastOutcome.NeedWandOrStaff:
                return new DungeonSpellResult(DungeonSpellOutcome.NeedWandOrStaff);
            case SpellCastOutcome.NothingReady:
                return new DungeonSpellResult(DungeonSpellOutcome.NothingReady);
            case SpellCastOutcome.NoCharge:
                return new DungeonSpellResult(DungeonSpellOutcome.NoCharge);
        }

        int down = state.MapNumber == TowerMap ? -1 : 1;
        bool fixLadder = (bugs ?? OriginalBugs.Faithful).FixDungeonLadderSpell;
        return SpellCasting.ReadiedSpell(state) switch
        {
            1 => Light(state),
            2 => ChangeLevel(state, down, fixLadder),
            3 => ChangeLevel(state, -down, fixLadder),
            4 => RemoveWall(state),
            5 => Leave(state),
            6 => random.Next() >= PrayerFails ? Failed() : KillAhead(state, random),
            7 => Missile(state, random),
            8 => Teleport(state, random),
            _ => KillAhead(state, random)
        };
    }

    private static DungeonSpellResult Failed() => new(DungeonSpellOutcome.Failed);

    private static DungeonSpellResult Light(OverworldState state)
    {
        state.StepToggle = LightTurns;
        return new DungeonSpellResult(DungeonSpellOutcome.Lit);
    }

    // 3224-326f. The original never sets [23], [24] here: they still hold the cell behind the player, written last by the renderer (6061-606e) at the end of the turn
    // before. That cell on the new level must be empty, not the one the player arrives on (bugs row 25).
    private static DungeonSpellResult ChangeLevel(OverworldState state, int step, bool fixLadder)
    {
        int level = state.DungeonLevel + step;
        if (level < 0)
        {
            return Leave(state);
        }

        if (level >= DungeonMap.LevelCount)
        {
            return Failed();
        }

        byte x = fixLadder ? state.X : (byte)(state.X - state.FacingX);
        byte y = fixLadder ? state.Y : (byte)(state.Y - state.FacingY);
        if (DungeonState.Cells(state).CellAt((byte)level, x, y) != 0)
        {
            return Failed();
        }

        state.DungeonLevel = (byte)level;
        return new DungeonSpellResult(DungeonSpellOutcome.LevelChanged);
    }

    // 3272-329f: row and column 0 are refused; any cell with bit 7 (wall, door, hidden door) becomes empty floor.
    private static DungeonSpellResult RemoveWall(OverworldState state)
    {
        byte x = (byte)((state.X + state.FacingX) & CellCoordinateMask);
        byte y = (byte)((state.Y + state.FacingY) & CellCoordinateMask);
        DungeonMap cells = DungeonState.Cells(state);
        if (x == 0 || y == 0 || (cells.CellAt(state.DungeonLevel, x, y) & WallBit) == 0)
        {
            return Failed();
        }

        cells.SetCell(state.DungeonLevel, x, y, 0);
        return new DungeonSpellResult(DungeonSpellOutcome.WallRemoved);
    }

    // 32a2 jumps to 3844.
    private static DungeonSpellResult Leave(OverworldState state)
    {
        var fault = StepRules.TryReturnToWorld(state);
        return fault is null ? new DungeonSpellResult(DungeonSpellOutcome.Left) : new DungeonSpellResult(DungeonSpellOutcome.Faulted, Fault: fault);
    }

    // 32d2-32fe: one try at an odd column and row.
    private static DungeonSpellResult Teleport(OverworldState state, IRandomByte random)
    {
        byte x = (byte)((random.Next() & CellCoordinateMask) | 1);
        byte y = (byte)((random.Next() & CellCoordinateMask) | 1);
        if (DungeonState.Cells(state).CellAt(state.DungeonLevel, x, y) != 0)
        {
            return Failed();
        }

        state.X = x;
        state.Y = y;
        return new DungeonSpellResult(DungeonSpellOutcome.Teleported);
    }

    private static DungeonSpellResult KillAhead(OverworldState state, IRandomByte random)
    {
        int slot = FindAhead(state);
        return slot == 0 ? Failed() : new DungeonSpellResult(DungeonSpellOutcome.MonsterKilled, DungeonMonsters.Kill(state, slot, random));
    }

    // 32ad-32cf: the damage is twice the byte [56] plus 0x1e and the carry of the doubling, in plain bytes. CMC at 32c0 (no STC before it) turns the carry of that ADC
    // into the borrow of the SBB, so the monster loses one more point unless the ADC carried.
    private static DungeonSpellResult Missile(OverworldState state, IRandomByte random)
    {
        int slot = FindAhead(state);
        if (slot == 0)
        {
            return Failed();
        }

        int doubled = state.PlayerBytes[ExperienceOffset] * 2;
        int sum = (byte)doubled + MissileBase + (doubled >> 8);
        int taken = (byte)sum + (sum > byte.MaxValue ? 0 : 1);
        byte health = state.Monsters[DungeonMonsters.Health, slot];
        if (health < taken)
        {
            return new DungeonSpellResult(DungeonSpellOutcome.MonsterKilled, DungeonMonsters.Kill(state, slot, random));
        }

        state.Monsters[DungeonMonsters.Health, slot] = (byte)(health - taken);
        return new DungeonSpellResult(DungeonSpellOutcome.MonsterHit);
    }

    // 330c-334c: slots 31 to 1, a living monster on this level in the cell ahead; 0 means none.
    private static int FindAhead(OverworldState state)
    {
        byte x = (byte)(state.X + state.FacingX);
        byte y = (byte)(state.Y + state.FacingY);
        for (int slot = MonsterBlock.SlotCount - 1; slot > 0; slot--)
        {
            if (state.Monsters[DungeonMonsters.Kind, slot] != 0 && state.Monsters[DungeonMonsters.Level, slot] == state.DungeonLevel
                && state.Monsters[DungeonMonsters.X, slot] == x && state.Monsters[DungeonMonsters.Y, slot] == y)
            {
                return slot;
            }
        }

        return 0;
    }
}
