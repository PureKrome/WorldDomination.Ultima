namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>
/// A DOS keystroke as INT 21h AH=07 reports it: an ASCII byte, or zero followed by a scan code for extended keys.
/// </summary>
public readonly record struct DosKey(byte Ascii, byte Scan = 0)
{
    public const byte ScanLeft = 0x4b, ScanRight = 0x4d, ScanUp = 0x48, ScanDown = 0x50, ScanF1 = 0x3b, ScanF10 = 0x44;

    public static DosKey Enter { get; } = new(0x0d);

    /// <summary>ULTIMA 1000:3db0 poll_key: any ASCII key, the four arrows and F1-F10 are returned; other extended keys read as no key.</summary>
    public bool IsAccepted => Ascii != 0 || Scan is ScanLeft or ScanRight or ScanUp or ScanDown or >= ScanF1 and <= ScanF10;
}
