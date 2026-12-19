namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>The names of the <see cref="DisplayAdapter"/> values as written in <c>settings.json</c> and on the command line.</summary>
public static class DisplayAdapters
{
    /// <summary>The adapter used when none is chosen.</summary>
    public const DisplayAdapter Default = DisplayAdapter.Cga;

    /// <summary>Every adapter the port supports.</summary>
    public static IReadOnlyList<DisplayAdapter> Supported { get; } = [DisplayAdapter.Cga];

    /// <summary>The lower-case name of an adapter.</summary>
    public static string NameOf(DisplayAdapter adapter) => adapter switch
    {
        DisplayAdapter.Cga => "cga",
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    /// <summary>Reads a name (letter case is ignored); false when it is blank or not a supported adapter.</summary>
    public static bool TryParse(string? text, out DisplayAdapter adapter)
    {
        foreach (var candidate in Supported)
        {
            if (string.Equals(text?.Trim(), NameOf(candidate), StringComparison.OrdinalIgnoreCase))
            {
                adapter = candidate;
                return true;
            }
        }

        adapter = Default;
        return false;
    }
}
