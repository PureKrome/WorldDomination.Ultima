using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>X</c>-it command (<c>cmd_X_xit</c>, <c>44d4-4541</c>): leaves a vehicle. On foot it prints <c>WHAT?</c> (so always in a tower or dungeon, where no vehicle can be had). The
/// terrain value <c>[14]</c> must be 4, or 0 for the frigate (<c>[13] = 0x24</c>); the vehicle's tile (<c>[13] * 2</c>) is put on the cell and the avatar becomes the class's
/// figure. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public static class XitCommand
{
    /// <summary>The text at <c>44d7</c>.</summary>
    public const string Prompt = "X-IT";

    /// <summary>The text at <c>44e6</c>.</summary>
    public const string What = " WHAT?";

    /// <summary>The text at <c>4515</c>.</summary>
    public const string NotHere = "-NOT HERE!";

    private const byte LandTerrain = 4;
    private const byte WaterTerrain = 0;
    private const byte FrigateAvatar = 0x24;

    /// <summary>Runs the command.</summary>
    public static CommandResult Run(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.AvatarTile >= OverworldState.OnFootAvatarBase)
        {
            return new CommandResult(Prompt + What, CommandEnd.Beeped);
        }

        if (!WorldMap.Contains(state.X, state.Y))
        {
            return new CommandResult(Prompt, CommandEnd.OutsideMap);
        }

        byte terrain = state.TerrainUnderPlayer;
        if (terrain != LandTerrain && !(terrain == WaterTerrain && state.AvatarTile == FrigateAvatar))
        {
            return new CommandResult(Prompt + NotHere, CommandEnd.Beeped);
        }

        state.Map.SetTile(state.X, state.Y, (byte)(state.AvatarTile * 2));
        state.AvatarTile = (byte)(OverworldState.OnFootAvatarBase + (2 * state.PlayerBytes[PlayerOffsets.Class]));
        return new CommandResult(Prompt, CommandEnd.Completed);
    }
}
