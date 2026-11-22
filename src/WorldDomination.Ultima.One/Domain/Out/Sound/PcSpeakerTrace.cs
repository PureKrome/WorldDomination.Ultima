namespace WorldDomination.Ultima.One.Domain.Out.Sound;

/// <summary>Records the port 61h writes and delay loops of one OUT sound routine.</summary>
internal sealed class PcSpeakerTrace
{
    private readonly List<PcSpeakerPulse> _pulses = [];
    private bool _level;
    private int _pending;

    /// <summary>Adds <paramref name="loops" /> delay-loop iterations at the current level.</summary>
    internal void Delay(int loops) => _pending += loops;

    /// <summary>Delay for a register used as <c>dec r8 / jnz</c>: zero counts down 256 times.</summary>
    internal void Delay8(byte register) => Delay(register == 0 ? 256 : register);

    /// <summary>Writes the speaker level (<c>out 61h,al</c>).</summary>
    internal void Write(bool high)
    {
        Flush();
        _level = high;
    }

    /// <summary>Restores the original (silent) port value and returns the pulses.</summary>
    internal IReadOnlyList<PcSpeakerPulse> Finish()
    {
        Write(high: false);
        return _pulses;
    }

    private void Flush()
    {
        if (_pending == 0)
        {
            return;
        }

        if (_pulses.Count > 0 && _pulses[^1].High == _level)
        {
            _pulses[^1] = _pulses[^1] with { Loops = _pulses[^1].Loops + _pending };
        }
        else
        {
            _pulses.Add(new(_level, _pending));
        }

        _pending = 0;
    }
}
