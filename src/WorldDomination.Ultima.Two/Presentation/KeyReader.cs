using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// <c>get_key</c> (<c>4f4d</c>): the one place the game reads the keyboard. The host puts keys in a 15-key BIOS buffer; each call takes one and then <b>throws away every other key
/// waiting</b> (<c>4f69-4f74</c>), so there is no type-ahead. Ctrl+E, Ctrl+N and Ctrl+W come back as key 0 without that clean-out (<c>4f58-4f66</c>); Ctrl+S flips the sound flag
/// <c>[54d]</c> and returns no key; Ctrl+Left and Ctrl+Right change the game speed and return no key; the four arrows become <c>0e 19 05 17</c> (north, south, east, west); any
/// other extended key comes back as key 0; letters are upper-cased (<c>4fd3-4fdb</c>).
/// </summary>
/// <param name="speed">The game speed Ctrl+Left and Ctrl+Right change.</param>
public sealed class KeyReader(GameSpeed speed)
{
    /// <summary>The BIOS keyboard buffer holds 15 keys; a key pressed when it is full is lost.</summary>
    public const int BufferSize = 15;

    /// <summary>North (<c>[26e]</c>): the up arrow's code.</summary>
    public const byte North = 0x0e;

    /// <summary>South (<c>[26f]</c>).</summary>
    public const byte South = 0x19;

    /// <summary>East (<c>[270]</c>).</summary>
    public const byte East = 0x05;

    /// <summary>West (<c>[271]</c>).</summary>
    public const byte West = 0x17;

    private const byte CtrlE = 0x05;
    private const byte CtrlN = 0x0e;
    private const byte CtrlW = 0x17;
    private const byte CtrlSAscii = 0x13;
    private const byte LowerA = (byte)'a';
    private const byte LowerZ = (byte)'z';
    private const byte UpperCaseMask = 0xdf;
    private const int ScanShift = 8;
    private const int AsciiMask = 0xff;

    private readonly GameSpeed _speed = speed ?? throw new ArgumentNullException(nameof(speed));
    private readonly Queue<ushort> _buffer = new();

    /// <summary>The sound-off flag <c>[54d]</c>, flipped by Ctrl+S. The speaker routines test it: with it set they are silent.</summary>
    public bool SoundOff { get; private set; }

    /// <summary>How many times Ctrl+S was pressed (U2-H7): the host shows the new state after a press.</summary>
    public int SoundPresses { get; private set; }

    /// <summary>Puts a key in the buffer unless it is full.</summary>
    public void Enqueue(ushort key)
    {
        if (_buffer.Count < BufferSize)
        {
            _buffer.Enqueue(key);
        }
    }

    /// <summary>Empties the buffer (a mode change in the host, such as closing the settings screen).</summary>
    public void Clear() => _buffer.Clear();

    /// <summary>One call of <c>get_key</c>: the key it returns, or null when it returns none.</summary>
    public byte? Read()
    {
        if (!_buffer.TryDequeue(out ushort key))
        {
            return null;
        }

        byte ascii = (byte)(key & AsciiMask);
        byte scan = (byte)(key >> ScanShift);
        if (ascii is CtrlE or CtrlN or CtrlW)
        {
            return 0;
        }

        _buffer.Clear();
        if (ascii == CtrlSAscii)
        {
            SoundOff = !SoundOff;
            SoundPresses++;
            return null;
        }

        if (ascii != 0)
        {
            return ascii is >= LowerA and <= LowerZ ? (byte)(ascii & UpperCaseMask) : ascii;
        }

        // The speed keys return AH=0, which is "no key", whether or not the speed moved.
        if (key == BiosKeys.CtrlRight)
        {
            _speed.Faster();
            return null;
        }

        if (key == BiosKeys.CtrlLeft)
        {
            _speed.Slower();
            return null;
        }

        return scan switch
        {
            0x48 => North,
            0x50 => South,
            0x4d => East,
            0x4b => West,
            _ => 0,
        };
    }
}
