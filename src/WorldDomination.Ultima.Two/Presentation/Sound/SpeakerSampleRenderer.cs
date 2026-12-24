using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>
/// Renders speaker notes to 16-bit mono square-wave PCM. Sample <c>n</c> is the speaker's level at the time <c>n / SampleRate</c> after the first note began, and each note covers
/// the samples whose time falls inside it. The note boundaries are exact integers counted from the start of the sound, so thousands of notes of 70 µs do not drift. The wave
/// starts high, keeps its phase when only the divisor changes, and starts high again after a silence (<c>speaker_start</c> programs the PIT mode again).
/// </summary>
public sealed class SpeakerSampleRenderer : ISpeakerSink
{
    /// <summary>The PCM sample rate in samples per second (a host choice).</summary>
    public const int SampleRate = 44_100;

    /// <summary>The level of the high half of the wave; the low half is its negative and silence is 0 (a host choice, about a quarter of full scale; decision U2-G8).</summary>
    public const short Amplitude = 8_000;

    private const long InstructionsPerSecond = (long)(1_000_000 / BootTiming.InstructionMicroseconds);

    private readonly List<short> _samples = [];
    private long _now; // instructions since the first note began
    private double _phase; // the part of the wave's cycle that has passed at _now, 0 to 1

    /// <summary>Renders the whole of <paramref name="timeline"/>; empty when it has no notes (the sound is off).</summary>
    public static short[] Render(SpeakerTimeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        var renderer = new SpeakerSampleRenderer();
        timeline.PlayTo(renderer);
        return renderer.ToArray();
    }

    /// <inheritdoc/>
    public void Play(SpeakerNote note)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(note.Instructions);
        long end = _now + note.Instructions;
        long lastSample = FirstSampleAt(end);
        double cyclesPerInstruction = note.Frequency / InstructionsPerSecond;
        for (long sample = FirstSampleAt(_now); sample < lastSample; sample++)
        {
            double elapsed = ((double)sample * InstructionsPerSecond / SampleRate) - _now;
            _samples.Add(note.Audible ? Level(_phase + (elapsed * cyclesPerInstruction)) : (short)0);
        }

        _phase = note.Audible ? Fraction(_phase + (note.Instructions * cyclesPerInstruction)) : 0;
        _now = end;
    }

    /// <summary>The samples of the notes played so far.</summary>
    public short[] ToArray() => [.. _samples];

    // The first sample at or after a time: the time in samples, rounded up.
    private static long FirstSampleAt(long instructions) => ((instructions * SampleRate) + InstructionsPerSecond - 1) / InstructionsPerSecond;

    private static short Level(double phase) => Fraction(phase) < 0.5 ? Amplitude : (short)-Amplitude;

    private static double Fraction(double value) => value - Math.Floor(value);
}
