using System.Reflection;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The five time-period symbols (U2-H2, #267) and the names the optional <c>showTimePeriod</c> extra prints on row 24. The symbols are the port's own 8 x 8 drawings, kept in the
/// embedded text file <c>TimePeriodSymbols.txt</c> (not a copy of the manual's art). They are printed as the text codes 1 to 5, which <see cref="ScreenFont"/> draws.
/// </summary>
public static class TimePeriodSymbols
{
    /// <summary>The text code of the first symbol (era 0, Legends); era <c>n</c> is <c>FirstCode + n</c>.</summary>
    public const byte FirstCode = 1;

    /// <summary>The text code printed while the period is not known yet.</summary>
    public const char Unknown = '?';

    /// <summary>The name of each era, 0 to 4, as printed beside its symbol.</summary>
    public static IReadOnlyList<string> Names { get; } = ["LEGENDS", "PANGEA", "B.C.", "A.D.", "AFTERMATH"];

    internal const string ResourceName = "WorldDomination.Ultima.Two.Presentation.TimePeriodSymbols.txt";

    private const int Rows = 8;
    private static readonly Lazy<byte[][]> Masks = new(() => Parse(ReadResource()));

    /// <summary>The 8 rows of a symbol (bit 0x80 is the leftmost pixel), or empty for a code that is not a symbol.</summary>
    public static ReadOnlySpan<byte> Mask(byte code) => code is >= FirstCode and < FirstCode + Domain.Saves.PlayerSidecar.EraCount ? Masks.Value[code - FirstCode] : [];

    /// <summary>The text of row 24 for an era: the symbol and the name, or just <c>?</c> when its sign has not been read.</summary>
    public static string RowText(int era, bool known) => known ? (char)(FirstCode + era) + Names[era] : Unknown.ToString();

    /// <summary>Reads the symbols from the lines of the data file: eight rows of <c>.</c> and <c>#</c> per symbol, five symbols.</summary>
    internal static byte[][] Parse(string text)
    {
        var rows = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(line => line[0] != ';').ToArray();
        if (rows.Length != Rows * Domain.Saves.PlayerSidecar.EraCount || rows.Any(row => row.Length != Rows || row.Any(c => c is not ('.' or '#'))))
        {
            throw new InvalidDataException("TimePeriodSymbols.txt must hold five symbols of eight rows of eight '.' or '#'.");
        }

        return [.. rows.Chunk(Rows).Select(symbol => symbol.Select(row => row.Aggregate((byte)0, (mask, c) => (byte)((mask << 1) | (c == '#' ? 1 : 0)))).ToArray())];
    }

    private static string ReadResource()
    {
        using var stream = typeof(TimePeriodSymbols).Assembly.GetManifestResourceStream(ResourceName) ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
