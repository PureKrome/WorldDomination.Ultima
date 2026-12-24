using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Spells;

/// <summary>
/// M)agic and C)ast (<c>cmd_M_magic</c> <c>3b92</c>, <c>cmd_C_cast</c> <c>310b</c>). All nine spells of the original act only in a tower or dungeon (<c>31e2-3309</c>,
/// after the map-number test at <c>31c9</c>); they are <see cref="Dungeon.DungeonSpells"/>. The texts, the error tone (<c>5e83</c>) and the sound (<c>5fc3</c>) are the
/// host's.
/// </summary>
public static class SpellCasting
{
    private const int ReadiedSpellOffset = 0x2d;
    private const int ItemBase = 0xa0;
    private const int WandItem = 1;
    private const int StaffItem = 2;
    private const int FirstSubMapWithEffects = 4;

    /// <summary>The readied spell, <c>[63]</c>: 0 means none, 1 to 9 name the spells <c>LIGHT</c> to <c>KILL</c> (the table at <c>4c60</c>, entry <c>0x24 + n</c>).</summary>
    public static byte ReadiedSpell(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.PlayerBytes[ReadiedSpellOffset];
    }

    /// <summary>M)agic (<c>3ba9-3bac</c>): the digit read by <c>2028</c> is stored as the readied spell. The original accepts every digit, 0 included, and checks nothing else.</summary>
    public static void ReadySpell(OverworldState state, int digit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentOutOfRangeException.ThrowIfNegative(digit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(digit, 9);
        state.PlayerBytes[ReadiedSpellOffset] = (byte)digit;
    }

    /// <summary>C)ast on maps 0-3.</summary>
    public static SpellCastOutcome Cast(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.MapNumber, (byte)(FirstSubMapWithEffects - 1));
        return TakeCharge(state);
    }

    // 310b-31c5, the same on every map: the tests, then one charge. Failed means a charge was taken.
    internal static SpellCastOutcome TakeCharge(OverworldState state)
    {
        var player = state.PlayerBytes;

        // 315d-3165: the two item counts are added as plain bytes (CLC; ADC), so two counts that add up to 256 also count as none; real saves hold BCD counts below 0x99.
        if ((byte)(player[ItemBase + WandItem] + player[ItemBase + StaffItem]) == 0)
        {
            return SpellCastOutcome.NeedWandOrStaff;
        }

        byte spell = player[ReadiedSpellOffset];
        if (spell == 0)
        {
            return SpellCastOutcome.NothingReady;
        }

        int charges = TalkOffsets.Spells + spell;
        if (player[charges] == 0)
        {
            return SpellCastOutcome.NoCharge;
        }

        // 31bb-31c5: STC; MOV; CMC; SBB 1; DAS takes one BCD charge.
        player[charges] = Bcd.SubtractWithBorrow(player[charges], 1, false, out _);
        return SpellCastOutcome.Failed;
    }
}
