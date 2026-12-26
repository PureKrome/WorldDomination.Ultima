using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>The two values the speaker routines read from the data segment: the sound-off flag <c>[54d]</c> and the delay word <c>[58c]</c>.</summary>
/// <param name="SoundOff">True when <c>[54d]</c> is not 0 (Ctrl-S toggled it): every routine returns at once and nothing sounds.</param>
/// <param name="DelayWord">The word <c>[58c]</c>, the delay table entry at byte offset <see cref="SpeakerTiming.SpinDelayIndex"/>; 0 at the start speed.</param>
public readonly record struct SpeakerConditions(bool SoundOff, ushort DelayWord)
{
    /// <summary>Reads <c>[58c]</c> from the game speed's delay table; <paramref name="steady"/> (U2-H8, #301) reads it as 0, the value at the fastest speed, whatever the speed.</summary>
    public static SpeakerConditions From(GameSpeed speed, bool soundOff, bool steady = false)
    {
        ArgumentNullException.ThrowIfNull(speed);
        return new SpeakerConditions(soundOff, steady ? (ushort)0 : (ushort)speed.DelayRounds(SpeakerTiming.SpinDelayIndex));
    }
}
