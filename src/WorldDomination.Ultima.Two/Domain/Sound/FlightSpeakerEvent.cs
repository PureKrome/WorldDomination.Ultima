namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>What the space flight asks of the speaker (the routines at <c>5cb2</c>, <c>5cd2</c> and <c>5ce4</c> as <c>6c4c</c>, <c>726b</c>, <c>7276</c> and <c>7289</c> call them).</summary>
public enum FlightSpeakerAction
{
    /// <summary><c>speaker_start</c> (<c>5cb2</c>, from <c>7276</c>): the divisor is programmed and, when <c>[54d]</c> is 0, the gate goes on.</summary>
    Start,

    /// <summary><c>speaker_set_divisor</c> with a count of 1 (<c>6c4c</c>, <c>726b</c>): a new divisor.</summary>
    SetDivisor,

    /// <summary><c>speaker_stop</c> (<c>5ce4</c>, from <c>7289</c>): the gate goes off.</summary>
    Stop,
}

/// <summary>One speaker call of the flight, and after how many stars of the running star pass it happened (0 before the first star, or outside a pass).</summary>
/// <param name="Action">The call.</param>
/// <param name="Divisor">The divisor for <see cref="FlightSpeakerAction.Start"/> and <see cref="FlightSpeakerAction.SetDivisor"/>; 0 for a stop.</param>
/// <param name="Star">The number of stars of the pass already moved (0-64).</param>
public readonly record struct FlightSpeakerEvent(FlightSpeakerAction Action, ushort Divisor, int Star);
