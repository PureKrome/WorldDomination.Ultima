using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// <c>G</c>et in a tower or dungeon (<c>36c3-3774</c>): opens the chest in the player's cell, which must be exactly <c>0x40</c> (so not one a monster stands on). The chest is
/// gone before the contents are decided. Level 15 holds tri-lithium; elsewhere a random byte of <c>0x40</c> or more is gold, and below that an item: a weapon on an even
/// level, armour on an odd one, picked up like one on the world map. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public static class DungeonGet
{
    /// <summary>The text at <c>36d9</c>.</summary>
    public const string Chest = " CHEST!\nIT CONTAINS ";

    /// <summary>The text at <c>3719</c>.</summary>
    public const string Gold = "GOLD!";

    /// <summary>The text at <c>3751</c>, before a weapon only.</summary>
    public const string A = "A ";

    /// <summary>The text at <c>375a</c>.</summary>
    public const string TriLithium = "TRI-LITHIUM!";

    private const byte ChestCell = 0x40;
    private const byte TriLithiumLevel = 15;
    private const byte FirstGoldRoll = 0x40;
    private const byte GoldRollMask = 0x1f;
    private const byte GoldDigitsMask = 0x77;
    private const int GoldOffset = 0x22;
    private const int TriLithiumOffset = 0xaf;

    /// <summary>Runs the command. The turn that follows is <see cref="DungeonTurn"/>.</summary>
    public static CommandResult Run(OverworldState state, IRandomByte random)
    {
        DungeonState.ThrowIfNotInside(state);
        ArgumentNullException.ThrowIfNull(random);

        DungeonMap cells = DungeonState.Cells(state);
        if (cells.CellAt(state.DungeonLevel, state.X, state.Y) != ChestCell)
        {
            return new CommandResult(GetCommand.Prompt + GetCommand.What, CommandEnd.Completed);
        }

        cells.SetCell(state.DungeonLevel, state.X, state.Y, 0);
        byte[] record = state.PlayerBytes;
        const string Opened = GetCommand.Prompt + Chest;
        if (state.DungeonLevel == TriLithiumLevel)
        {
            record[TriLithiumOffset] = FoundCounter.Increment(record[TriLithiumOffset]);
            return new CommandResult(Opened + TriLithium, CommandEnd.Completed);
        }

        if (random.Next() >= FirstGoldRoll)
        {
            // 3722-3740: (random and 0x1f) + 2 * level, masked to two decimal digits, added in BCD; a carry out of the high byte is dropped.
            byte gold = (byte)(((random.Next() & GoldRollMask) + (2 * state.DungeonLevel)) & GoldDigitsMask);
            record[GoldOffset + 1] = BcdSum.Add(record[GoldOffset + 1], gold, false, out bool carry);
            record[GoldOffset] = BcdSum.Add(record[GoldOffset], 0, carry, out _);
            return new CommandResult(Opened + Gold, CommandEnd.Completed);
        }

        bool armour = (state.DungeonLevel & 1) != 0;
        string text = Opened + (armour ? GetCommand.ArmourText : A + GetCommand.Weapon);
        return new CommandResult(text + GetCommand.Roll(record, random, armour), CommandEnd.Completed);
    }
}
