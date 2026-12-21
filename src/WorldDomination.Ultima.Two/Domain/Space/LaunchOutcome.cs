namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>What the <c>L</c> command did (<c>cmd_L_launch</c>, <c>38b0</c>).</summary>
public enum LaunchOutcome
{
    /// <summary>The player is in neither a rocket nor a plane: <c>LAUNCH WHAT?</c>.</summary>
    NotAVehicle,

    /// <summary>The player is in the plane; that flight is a separate part of the command and not ported yet (ledger row <c>cmd_L_launch</c>).</summary>
    PlaneNotPorted,

    /// <summary>The rocket has no fuel: <c>SHIP INCAPABLE OF LAUNCH!</c>.</summary>
    NoFuel,

    /// <summary>The rocket left; <see cref="LaunchResult.Flight"/> runs the flight.</summary>
    Flying,

    /// <summary>The launch could not save the world first (<c>WRONG DISK</c> in the original).</summary>
    Faulted
}
