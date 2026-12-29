using System.Text;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>Y</c>ell command (<c>cmd_Y_yell</c>, <c>4542-4567</c>): it prints <c>YELL WHAT?</c>, then reads keys (<c>4f4d</c>) and echoes each one (<c>53f4</c>, which is <c>put_char</c> with the high bit
/// masked) until the return key <c>0x0d</c>; the return is echoed as a new line and the command ends through <c>0a33</c>. Nothing is stored: what is yelled has no effect on the game. The key poll is the host's.
/// Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public sealed class YellSession
{
    private const byte ReturnKey = 0x0d;
    private const byte LineFeed = 0x0a;
    private const byte HighBitMask = 0x7f;

    private readonly StringBuilder _text = new();

    private YellSession() => _text.Append(PromptText);

    /// <summary>The text at <c>4545</c>: <c>YELL WHAT?</c> followed by <c>0x8d</c>, a new line.</summary>
    public const string PromptText = "YELL WHAT?\n";

    /// <summary>True once the return key was given.</summary>
    public bool Done { get; private set; }

    /// <summary>Starts the command.</summary>
    public static YellSession Start() => new();

    /// <summary>Returns the text printed since the last call.</summary>
    public string TakeText()
    {
        string text = _text.ToString();
        _text.Clear();
        return text;
    }

    /// <summary>Echoes one key; the return key ends the command. A key after the end is ignored.</summary>
    public void Answer(byte key)
    {
        if (Done)
        {
            return;
        }

        byte shown = (byte)(key & HighBitMask);
        _text.Append(shown is ReturnKey or LineFeed ? '\n' : (char)shown);
        Done = key == ReturnKey;
    }
}
