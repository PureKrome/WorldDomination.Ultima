using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.Domain.TimeDoors;

/// <summary>
/// The <c>N</c>egate time command (<c>cmd_N_negate</c>, <c>3bce-3c2e</c>): one STRANGE COIN is used up and the countdown <c>[26a]</c> is set to 20 turns. While it is not 0
/// the monster-move test <c>2199</c> refuses every move (<c>219c-21a3</c>), so monsters stand still. Evidence: docs/ultima2/exe/ULTIMAII-timedoors.md.
/// </summary>
public static class NegateTime
{
    /// <summary>The turns the effect lasts (<c>3c26</c>, 0x14).</summary>
    public const byte Turns = 20;

    /// <summary>The text printed when no coin is owned (<c>3be4</c>).</summary>
    public const string NoCoinText = "NEGATE TIME HOW?\rYOU'RE NOT EINSTEIN";

    /// <summary>The text printed when a coin is used (<c>3c10</c>).</summary>
    public const string CoinText = "NEGATE TIME\rYOU RUB A COIN...";

    /// <summary>Runs the command; returns the text printed (with the command echo) and whether a coin was used.</summary>
    public static (string Text, bool Used) Run(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        byte[] player = state.PlayerBytes;
        if (player[SpaceOffsets.StrangeCoin] == 0)
        {
            return (NoCoinText, false);
        }

        player[SpaceOffsets.StrangeCoin] = Bcd.SubtractWithBorrow(player[SpaceOffsets.StrangeCoin], 1, false, out _);
        state.NegateTimeTimer = Turns;
        return (CoinText, true);
    }
}
