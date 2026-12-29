using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;
using Bcd = WorldDomination.Ultima.Two.Domain.Overworld.Bcd;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The movement keys of the tower and dungeon loop (<c>27c0-29c4</c>): forward, turn left, turn right, step back and pass. The other keys go to the command
/// dispatcher, and a long wait without a key is a <see cref="Pass"/> (<c>27fb-282f</c>); the key reading is the host's. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public static class DungeonMove
{
    /// <summary>The text at <c>2862</c>.</summary>
    public const string Advance = "ADVANCE";

    /// <summary>The text at <c>2977</c>.</summary>
    public const string Retreat = "RETREAT";

    /// <summary>The text at <c>2874</c> and <c>298a</c>.</summary>
    public const string Blocked = "-BLOCKED!";

    /// <summary>The text at <c>2913</c>.</summary>
    public const string Left = "TURN LEFT";

    /// <summary>The text at <c>2945</c>.</summary>
    public const string Right = "TURN RIGHT";

    /// <summary>The text at <c>28ba</c>.</summary>
    public const string Trap = "\nARGH! A TRAP!\n";

    /// <summary>The text at <c>28e6</c>.</summary>
    public const string Escaped = "ESCAPED! BY USE OF TOOLS!";

    /// <summary>The letter printed 20 times while the player sleeps (<c>27d6</c>).</summary>
    public const char Sleep = 'Z';

    private const int SleepLetters = 0x14;
    private const byte CoordinateMask = 0x3f;

    /// <summary>
    /// The start of the loop (<c>27c1-27ee</c>): while <c>[26d]</c> is set no key is read; the countdown loses 1 and the turn runs. Returns null when the
    /// player can act.
    /// </summary>
    public static DungeonMoveResult? TakeSleepTurn(OverworldState state)
    {
        DungeonState.ThrowIfNotInside(state);
        if (state.ActionBlockTimer == 0)
        {
            return null;
        }

        state.ActionBlockTimer--;
        return new DungeonMoveResult(new string(Sleep, SleepLetters), CommandEnd.Completed, DungeonMoveOutcome.Asleep);
    }

    /// <summary>
    /// One step forward (<c>2861-290f</c>): refused when the cell ahead holds a monster or is exactly <c>0x80</c>; after the move a random byte below the level
    /// springs a trap, which puts the light out and then costs one tool, or kills a player with no tools.
    /// </summary>
    public static DungeonMoveResult Forward(OverworldState state, IRandomByte random)
    {
        DungeonState.ThrowIfNotInside(state);
        ArgumentNullException.ThrowIfNull(random);
        var flags = DungeonFlags.Read(DungeonState.Cells(state), DungeonState.Viewpoint(state));
        if (flags.ForwardBlocked)
        {
            return new DungeonMoveResult(Advance + Blocked, CommandEnd.Beeped, DungeonMoveOutcome.Blocked);
        }

        state.X = (byte)((state.X + state.FacingX) & CoordinateMask);
        state.Y = (byte)((state.Y + state.FacingY) & CoordinateMask);
        if (random.Next() >= state.DungeonLevel)
        {
            return new DungeonMoveResult(Advance, CommandEnd.Completed, DungeonMoveOutcome.Moved);
        }

        state.StepToggle = 0;
        byte[] record = state.PlayerBytes;
        if (record[PlayerOffsets.Tools] == 0)
        {
            state.Die();
            return new DungeonMoveResult(Advance + Trap, CommandEnd.Completed, DungeonMoveOutcome.Died);
        }

        record[PlayerOffsets.Tools] = Bcd.SubtractWithBorrow(record[PlayerOffsets.Tools], 1, borrowIn: false, out _);
        return new DungeonMoveResult(Advance + Trap + Escaped, CommandEnd.Completed, DungeonMoveOutcome.TrapEscaped);
    }

    /// <summary>One step back, keeping the facing (<c>2977-29b9</c>): refused when the cell behind holds a monster or has bit 7 set. There is no trap.</summary>
    public static DungeonMoveResult Back(OverworldState state)
    {
        DungeonState.ThrowIfNotInside(state);
        var flags = DungeonFlags.Read(DungeonState.Cells(state), DungeonState.Viewpoint(state));
        if (flags.BackwardBlocked)
        {
            return new DungeonMoveResult(Retreat + Blocked, CommandEnd.Beeped, DungeonMoveOutcome.Blocked);
        }

        state.X = (byte)((state.X - state.FacingX) & CoordinateMask);
        state.Y = (byte)((state.Y - state.FacingY) & CoordinateMask);
        return new DungeonMoveResult(Retreat, CommandEnd.Completed, DungeonMoveOutcome.Moved);
    }

    /// <summary>Turns left (<c>2912-2941</c>): the facing <c>(x, y)</c> becomes <c>(y, -x)</c>.</summary>
    public static DungeonMoveResult TurnLeft(OverworldState state)
    {
        DungeonState.ThrowIfNotInside(state);
        if (state.FacingY != 0)
        {
            state.FacingX = state.FacingY;
            state.FacingY = 0;
        }
        else
        {
            state.FacingY = Negate(state.FacingX);
            state.FacingX = 0;
        }

        return new DungeonMoveResult(Left, CommandEnd.Completed, DungeonMoveOutcome.Turned);
    }

    /// <summary>Turns right (<c>2944-2974</c>): the facing <c>(x, y)</c> becomes <c>(-y, x)</c>.</summary>
    public static DungeonMoveResult TurnRight(OverworldState state)
    {
        DungeonState.ThrowIfNotInside(state);
        if (state.FacingX != 0)
        {
            state.FacingY = state.FacingX;
            state.FacingX = 0;
        }
        else
        {
            state.FacingX = Negate(state.FacingY);
            state.FacingY = 0;
        }

        return new DungeonMoveResult(Right, CommandEnd.Completed, DungeonMoveOutcome.Turned);
    }

    /// <summary>The space bar, or no key in time (<c>29bc-29c4</c>, <c>2827-282f</c>).</summary>
    public static DungeonMoveResult Pass(OverworldState state)
    {
        DungeonState.ThrowIfNotInside(state);
        return new DungeonMoveResult(PassCommand.Text, CommandEnd.Completed, DungeonMoveOutcome.Passed);
    }

    private static byte Negate(byte value) => (byte)(0 - value);
}
