using WorldDomination.Ultima.Two.Domain.Overworld;
using Bcd = WorldDomination.Ultima.Two.Domain.Overworld.Bcd;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>I</c>gnite command (<c>cmd_I_ignite</c>, <c>3794-37da</c>). On maps 0-3 it only prints its name. In a tower or dungeon it needs a torch (<c>[64]</c>), uses one and sets
/// the light <c>[26]</c> to <c>0x96</c> turns; lighting over a burning torch still uses one. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public static class IgniteCommand
{
    /// <summary>The text at <c>3797</c>.</summary>
    public const string Prompt = "IGNITE TORCH";

    /// <summary>The text at <c>37b8</c>.</summary>
    public const string NoneOwned = "\nNONE OWNED!";

    /// <summary>The turns one torch burns (<c>37d4</c>).</summary>
    public const byte TorchTurns = 0x96;

    /// <summary>Runs the command.</summary>
    public static CommandResult Run(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.MapNumber < MapLimits.FirstTowerMap)
        {
            return new CommandResult(Prompt, CommandEnd.Completed);
        }

        byte[] record = state.PlayerBytes;
        if (record[CommandOffsets.Torches] == 0)
        {
            return new CommandResult(Prompt + NoneOwned, CommandEnd.Beeped);
        }

        record[CommandOffsets.Torches] = Bcd.SubtractWithBorrow(record[CommandOffsets.Torches], 1, borrowIn: false, out _);
        state.StepToggle = TorchTurns;
        return new CommandResult(Prompt, CommandEnd.Completed);
    }
}
