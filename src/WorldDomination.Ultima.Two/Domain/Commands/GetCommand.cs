using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>G</c>et command on the world map and in villages, towns and castles (<c>cmd_G_get</c>, <c>363b-3781</c> for <c>[4a]</c> under 4). It looks at the terrain value of the player's own cell, <c>[14]</c>: <c>0x2a</c> is
/// a piece of armour (<c>369b</c>), <c>0x2c</c> a weapon (<c>3665</c>); anything else prints <c>WHAT?</c>. Picking something up first replaces the cell with tile 8 (<c>361c-3638</c>), so the object is gone even when
/// the answer is <c>EMPTY!</c>. A random byte decides what was there: armour takes <c>random and 3</c> (0 is <c>EMPTY!</c>, else armour 1 to 3 gets one more, <c>[96 + n]</c>), a weapon takes <c>random and 7</c>
/// (0 is <c>EMPTY!</c>, else weapon 1 to 7 gets one more, <c>[76 + n]</c>). The counts are decimal adds that wrap at 99 (bugs row 20, <c>OriginalBugs.FixFoundCounterWrap</c>). The tower and dungeon half (<c>36c3-3781</c>:
/// chests, gold and tri-lithium, reading the cell with <c>1451</c>) belongs to the dungeon engine and is not ported. Evidence: docs/exe/ULTIMAII-commands.md.
/// </summary>
public static class GetCommand
{
    /// <summary>The text at <c>363e</c>.</summary>
    public const string Prompt = "GET";

    /// <summary>The text at <c>365b</c>.</summary>
    public const string What = " WHAT?";

    /// <summary>The text at <c>3668</c>.</summary>
    public const string Weapon = " WEAPON";

    /// <summary>The text at <c>369e</c>.</summary>
    public const string ArmourText = " ARMOUR";

    /// <summary>The text at <c>3690</c>.</summary>
    public const string Empty = " EMPTY!";

    private const byte ArmourTerrain = 0x2a;
    private const byte WeaponTerrain = 0x2c;
    private const byte ClearedTile = 8;
    private const int ArmourMask = 3;
    private const int WeaponMask = 7;

    /// <summary>Runs the command; <paramref name="random"/> is <c>random_byte</c> (<c>5217</c>).</summary>
    public static CommandResult Run(OverworldState state, IRandomByte random, OriginalBugs? bugs = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.MapNumber, (byte)3);
        bool fixWrap = (bugs ?? OriginalBugs.Faithful).FixFoundCounterWrap;
        byte terrain = state.TerrainUnderPlayer;
        if (terrain is not (ArmourTerrain or WeaponTerrain))
        {
            return new CommandResult(Prompt + What, CommandEnd.Completed);
        }

        string text = Prompt + (terrain == ArmourTerrain ? ArmourText : Weapon);
        if (!WorldMap.Contains(state.X, state.Y))
        {
            return new CommandResult(text, CommandEnd.OutsideMap);
        }

        state.Map.SetTile(state.X, state.Y, ClearedTile);
        byte[] record = state.PlayerBytes;
        int roll = random.Next() & (terrain == ArmourTerrain ? ArmourMask : WeaponMask);
        if (roll == 0)
        {
            return new CommandResult(text + Empty, CommandEnd.Completed);
        }

        int offset = (terrain == ArmourTerrain ? CommandOffsets.Armour : CommandOffsets.Weapons) + roll;
        record[offset] = FoundCounter.Increment(record[offset], fixWrap);
        return new CommandResult(text, CommandEnd.Completed);
    }
}
