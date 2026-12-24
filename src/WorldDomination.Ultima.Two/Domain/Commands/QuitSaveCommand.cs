using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>Q</c>uit/save command (<c>cmd_Q_quit_save</c>, <c>3dc7-3e4d</c>). It saves only on the world map (<c>[4a]</c> = 0, <c>3ddd-3de2</c>), only of Earth (<c>[6d]</c> = 0, <c>3dfa-3dff</c>) and only on foot
/// (<c>[13]</c> at or above <c>0x78</c>, <c>3e17-3e1c</c>), tested in that order; each refusal prints its line and beeps. Otherwise it prints <c>ONE MOMENT PLEASE!</c>, calls <c>22fd</c> and the game goes on:
/// nothing is left. Evidence: docs/exe/ULTIMAII-commands.md.
/// </summary>
public static class QuitSaveCommand
{
    /// <summary>The text at <c>3dca</c>.</summary>
    public const string Prompt = "QUIT OR SAVE GAME.";

    /// <summary>The text at <c>3de7</c>.</summary>
    public const string OnlyOutdoors = "\nONLY OUTDOORS!";

    /// <summary>The text at <c>3e04</c>.</summary>
    public const string OnlyOnEarth = "\nONLY ON EARTH!";

    /// <summary>The text at <c>3e21</c>.</summary>
    public const string OnlyOnFoot = "\nONLY ON FOOT!";

    /// <summary>The text at <c>3e36</c>.</summary>
    public const string OneMoment = "\nONE MOMENT PLEASE!";

    // The key the main loop stored in [5d] before it dispatched here (0936); it is saved with the record.
    private const byte CommandKey = (byte)'Q';

    /// <summary>Runs the command.</summary>
    public static QuitSaveResult Run(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.MapNumber != 0)
        {
            return Refused(OnlyOutdoors);
        }

        if (state.Destination != 0)
        {
            return Refused(OnlyOnEarth);
        }

        if (state.AvatarTile < OverworldState.OnFootAvatarBase)
        {
            return Refused(OnlyOnFoot);
        }

        state.PlayerBytes[CommandOffsets.LastKey] = CommandKey;
        var fault = state.SaveWorld();
        return new QuitSaveResult(Prompt + OneMoment, CommandEnd.Completed, fault);
    }

    private static QuitSaveResult Refused(string line) => new(Prompt + line, CommandEnd.Beeped);
}
