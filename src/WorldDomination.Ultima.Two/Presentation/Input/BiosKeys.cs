namespace WorldDomination.Ultima.Two.Presentation.Input;

/// <summary>The keys as the BIOS keyboard routine (INT 16h) hands them to <c>get_key</c>: the scan code in the high byte and the ASCII code in the low byte.</summary>
public static class BiosKeys
{
    /// <summary>ESC.</summary>
    public const ushort Escape = 0x011b;

    /// <summary>Enter.</summary>
    public const ushort Enter = 0x1c0d;

    /// <summary>Backspace.</summary>
    public const ushort Backspace = 0x0e08;

    /// <summary>The up arrow: no ASCII code, scan code <c>0x48</c> (<c>4f09</c>).</summary>
    public const ushort Up = 0x4800;

    /// <summary>The down arrow: scan code <c>0x50</c>.</summary>
    public const ushort Down = 0x5000;

    /// <summary>Page Up: scan code <c>0x49</c>.</summary>
    public const ushort PageUp = 0x4900;

    /// <summary>Page Down: scan code <c>0x51</c>.</summary>
    public const ushort PageDown = 0x5100;

    /// <summary>The right arrow: scan code <c>0x4d</c>.</summary>
    public const ushort Right = 0x4d00;

    /// <summary>The left arrow: scan code <c>0x4b</c>.</summary>
    public const ushort Left = 0x4b00;

    /// <summary>Ctrl+Left: <c>0x7300</c>, which <c>get_key</c> turns into a slower game speed (<c>4fa0</c>).</summary>
    public const ushort CtrlLeft = 0x7300;

    /// <summary>Ctrl+Right: <c>0x7400</c>, a faster game speed (<c>4f89</c>).</summary>
    public const ushort CtrlRight = 0x7400;

    /// <summary>Ctrl+S: ASCII <c>0x13</c>, the sound switch (<c>4f77</c>).</summary>
    public const ushort CtrlS = 0x1f13;

    /// <summary>A printable ASCII character, as a key that has no scan code of its own in the port (the game only reads the ASCII byte).</summary>
    public static ushort Character(char value) => (ushort)(value & 0x7f);
}
