using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>
/// The rocket half of the <c>L</c> command (<c>38b0-3961</c>). Launching from the world map of Earth parks the rocket where it stood and saves the world before the flight
/// (<c>393b-395a</c>); from any other place nothing is saved. The plane half (<c>39fa-3b8f</c>) is <see cref="PlaneFlight"/>. Evidence: docs/ultima2/exe/ULTIMAII-space.md.
/// </summary>
public static class RocketLaunch
{
    private const byte PlaneAvatar = 0x26;
    private const byte RocketAvatar = 0x28;

    /// <summary>Runs the command up to the start of the flight.</summary>
    public static LaunchResult Launch(OverworldState state, IRandomByte random, Action<SpaceFlight>? onFrame = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        if (state.AvatarTile == PlaneAvatar)
        {
            return new LaunchResult(LaunchOutcome.InPlane, string.Empty);
        }

        if (state.AvatarTile != RocketAvatar)
        {
            return new LaunchResult(LaunchOutcome.NotAVehicle, "LAUNCH WHAT?");
        }

        const string Echo = "LAUNCH--ROCKET";
        byte[] player = state.PlayerBytes;
        if (player[SpaceOffsets.Fuel] == 0)
        {
            return new LaunchResult(LaunchOutcome.NoFuel, Echo + "\rA METALLIC VOICE SAYS:\rSHIP INCAPABLE OF LAUNCH!");
        }

        string text = Echo + "\rPREPARE FOR LAUNCH!";
        if (state.Destination == 0 && state.MapNumber == 0)
        {
            player[PlayerOffsets.RocketX] = state.X;
            player[PlayerOffsets.RocketY] = state.Y;
            player[PlayerOffsets.RocketFlag] = 1;
            var fault = state.SaveWorld();
            if (fault is not null)
            {
                return new LaunchResult(LaunchOutcome.Faulted, text, Fault: fault);
            }
        }

        return new LaunchResult(LaunchOutcome.Flying, text, SpaceFlight.Begin(state, random, onFrame));
    }
}
