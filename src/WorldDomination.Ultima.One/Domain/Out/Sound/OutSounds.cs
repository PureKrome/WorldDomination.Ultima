namespace WorldDomination.Ultima.One.Domain.Out.Sound;

/// <summary>
/// The ten sound routines OUT reaches through <c>play_sound</c> (1000:0476) and the jump table at
/// DS:24ca (1000:ae48). Each one bit-bangs the PC speaker through port 61h with
/// <c>dec/jnz</c> delay loops, so a routine is fully described by its pulse list. SPACE's table (5d43-5e15, reached
/// through 5d26 and DS:1152) decodes to the same ten routines, so SPACE plays through this class too (see
/// <c>SpaceSounds</c>). MONDAIN's table at DS:0aa2 (code 3d3d-3e0f) holds the same ten routines, so its requests
/// are played through this class too.
/// </summary>
public static class OutSounds
{
    /// <summary>Number of routines in the DS:24ca table; <c>ae48</c> ignores any id above this.</summary>
    public const int Count = 10;

    // The original loops are CPU-speed dependent. The Steam release runs under DOSBox with fixed
    // cycles=500 (dosboxULTIMA1.conf): 500,000 instructions per second, and one delay loop is
    // dec + jnz = 2 instructions, so 250,000 loops per second (4 microseconds each).
    private const double InstructionsPerSecond = 500_000;
    private const double InstructionsPerLoop = 2;

    private static readonly IReadOnlyList<PcSpeakerPulse>[] Routines =
    [
        Buzz(),
        Click(),
        Sweep(bl: 200, dh: 0x7e),
        Sweep(bl: 255, dh: 0x7e),
        Sweep(bl: 8, dh: 0x7e),
        Warble(bl: 0xc0, bh: 0x3c),
        Rise(),
        Warble(bl: 5, bh: 0x0f),
        Fall(),
        Sweep(bl: 4, dh: 0)
    ];

    /// <summary>Seconds one delay-loop iteration takes under the Steam release's DOSBox setting.</summary>
    public static double LoopSeconds => InstructionsPerLoop / InstructionsPerSecond;

    /// <summary>Gets the pulses of routine <paramref name="id" />, or empty if <c>ae48</c> would ignore it.</summary>
    public static IReadOnlyList<PcSpeakerPulse> Pulses(int id) => (uint)id < Count ? Routines[id] : [];

    // ae65: 16 writes, 1000 loops each.
    private static IReadOnlyList<PcSpeakerPulse> Buzz()
    {
        var trace = new PcSpeakerTrace();
        bool high = false;
        for (int i = 0; i < 16; i++)
        {
            trace.Write(high);
            high = !high;
            trace.Delay(1000);
        }

        return trace.Finish();
    }

    // ae7d: 48 writes, 0x163 loops each. This is the sound most commands play.
    private static IReadOnlyList<PcSpeakerPulse> Click()
    {
        var trace = new PcSpeakerTrace();
        bool high = false;
        for (int i = 0; i < 0x30; i++)
        {
            trace.Write(high);
            high = !high;
            trace.Delay(0x163);
        }

        return trace.Finish();
    }

    // ae9b/aea2/aea9 share aead; af37 is a copy with dh starting at zero. dh grows by 5 (8-bit) per write.
    private static IReadOnlyList<PcSpeakerPulse> Sweep(byte bl, byte dh)
    {
        var trace = new PcSpeakerTrace();
        bool high = false;
        do
        {
            dh = unchecked((byte)(dh + 5));
            trace.Delay8(dh);
            trace.Write(high);
            high = !high;
            bl--;
        }
        while (bl != 0);

        return trace.Finish();
    }

    // aed0: delay shrinks from 0xa0 to 1 loops, one write per step.
    private static IReadOnlyList<PcSpeakerPulse> Rise()
    {
        var trace = new PcSpeakerTrace();
        bool high = false;
        for (byte bh = 0xa0; bh != 0; bh--)
        {
            trace.Delay(bh);
            trace.Write(high);
            high = !high;
        }

        return trace.Finish();
    }

    // aec9 and aeea share aeee: ch counts down and cl up (26 steps), bh repeats per step.
    private static IReadOnlyList<PcSpeakerPulse> Warble(byte bl, byte bh)
    {
        var trace = new PcSpeakerTrace();
        bool high = false;
        byte ch = bl;
        byte cl = 1;
        do
        {
            for (byte dl = bh; dl != 0; dl--)
            {
                trace.Delay8(ch);
                trace.Write(high);
                high = !high;
                trace.Delay8(cl);
                trace.Write(high);
                high = !high;
            }

            ch--;
            cl++;
        }
        while (cl != 0x1b);

        return trace.Finish();
    }

    // af1e: bl counts 0xfb down to 1; each write is followed by 256 - bl loops.
    private static IReadOnlyList<PcSpeakerPulse> Fall()
    {
        var trace = new PcSpeakerTrace();
        bool high = false;
        for (byte bl = 0xfb; bl != 0; bl--)
        {
            trace.Write(high);
            high = !high;
            trace.Delay(256 - bl);
        }

        return trace.Finish();
    }
}
