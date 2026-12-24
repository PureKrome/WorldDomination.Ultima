namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>The side effects of a step the host has to show or play; the game state changes are already applied.</summary>
[Flags]
public enum StepEffects
{
    /// <summary>Nothing for the host to do.</summary>
    None = 0,

    /// <summary>The walking sound (<c>5ec7</c> twice with delays, <c>2557</c>, <c>2575-2596</c>); played for every step by a horse-like avatar (<c>0x22</c>) or on foot.</summary>
    FootstepSound = 1,

    /// <summary>The tile with view value 2 cost 5 hit points (<c>2491-24ae</c>).</summary>
    TileDamage = 2,

    /// <summary>The tile with view value <c>0x2e</c> was crossed with the RING: a text and the sound <c>5ef2</c> (<c>24b5-24dd</c>).</summary>
    RingFieldCrossed = 4,

    /// <summary>The tile with view value <c>0x2e</c> was entered without the RING: a text, the sound <c>5ef2</c> and a loss of 1000 hit points (<c>24e0-251d</c>).</summary>
    RingFieldBurned = 8,

    /// <summary>The movement countdown <c>[26b]</c> is running: a text and a refusal (<c>2520-2538</c>).</summary>
    MovementTimerBlocked = 16,

    /// <summary>The tone sweep <c>5fa6</c> played twice around stepping through the era gate (<c>26a5</c>, <c>26f2</c>).</summary>
    EraGateSound = 32,

    /// <summary>
    /// The horse's own footstep alone (<c>2557</c>): the food charge before the walk killed the player (<c>2627-264b</c>), so <see cref="FootstepSound"/> is not set.
    /// </summary>
    HorseFootstepOnly = 64
}
