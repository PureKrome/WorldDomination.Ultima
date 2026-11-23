namespace WorldDomination.Ultima.One.Domain.Space;

public sealed partial class SpaceFlightSession
{
    private SpaceStats? _stats;

    /// <summary>The Ztats prompt (5ae8) and where the host draws it; shown whenever <see cref="ShowingStats"/>.</summary>
    public static (int Column, int Row, string Text) StatsPrompt { get; } =
        (SpaceStats.PromptColumn, SpaceStats.PromptRow, SpaceStats.Prompt);

    /// <summary>Gets whether the modal Ztats screen is visible.</summary>
    public bool ShowingStats => _stats is not null;

    /// <summary>Gets the Ztats text now on screen: header, this page's entries and the More marker.</summary>
    public IReadOnlyList<SpaceTextCell> StatsCells => _stats?.Cells ?? [];

    /// <summary>Gets the palette index SPACE uses for a text color on this video adapter (5f5e).</summary>
    public int ColorIndex(SpaceTextColor color) => (_assets.Adapter == Launcher.VideoAdapter.Cga, color) switch
    {
        (true, SpaceTextColor.Accent) => 2,
        (true, SpaceTextColor.Highlight) => 1,
        (true, _) => 3,
        (false, SpaceTextColor.Plain) => 15,
        (false, SpaceTextColor.Accent) => 1,
        (false, SpaceTextColor.Highlight) => 12,
        _ => 11
    };

    // 3d6d: Z prints "Ztats", clears the view and shows the screen (662f); the scene is redrawn afterwards (259e).
    private string StartStats()
    {
        _session.Log.PrintLine("Ztats");
        _scene.ClearRectangle(8, 8, 311, 151);
        _stats = new(_session.RecordSnapshot(), _assets);
        return string.Empty;
    }

    /// <summary>
    /// Waits for Space or Enter (5ae8, 57cc); other keys are ignored and nothing times out. The key moves to the next
    /// page, or closes the screen and redraws the view.
    /// </summary>
    public bool PollStats(Func<byte> readKey)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        if (_stats is not { } stats || readKey() is not ((byte)' ' or (byte)'\r'))
        {
            return false;
        }

        if (stats.HasNextPage)
        {
            // 64e6 clears the entry rows (pixel y 39 and below) before the next page is laid out.
            stats.NextPage();
            _scene.ClearRectangle(8, 39, 311, 151);
            return true;
        }

        _stats = null;
        if (IsFrontView)
        {
            _front.Redraw();
        }
        else
        {
            Redraw();
        }

        return true;
    }
}
