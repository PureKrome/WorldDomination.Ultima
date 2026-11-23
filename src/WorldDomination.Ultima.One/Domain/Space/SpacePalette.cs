using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>SPACE's per-adapter text colours (<c>5f5e</c> sets <c>DS:5ad4</c>-<c>5ada</c>).</summary>
public static class SpacePalette
{
    /// <summary>Gets the palette index of a text colour slot on a video adapter.</summary>
    public static int Index(VideoAdapter adapter, SpaceTextColor color) => (adapter == VideoAdapter.Cga, color) switch
    {
        (true, SpaceTextColor.Accent) => 2,
        (true, SpaceTextColor.Highlight) => 1,
        (true, _) => 3,
        (false, SpaceTextColor.Plain) => 15,
        (false, SpaceTextColor.Accent) => 1,
        (false, SpaceTextColor.Highlight) => 12,
        _ => 11
    };
}
