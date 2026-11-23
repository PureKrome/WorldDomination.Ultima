namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>OUT's text colour slots: <c>DS:3a70</c> (plain), <c>DS:3a76</c> (list entries) and <c>DS:3a74</c> (the readied entry).</summary>
public enum OutTextColor
{
    /// <summary>Slot <c>3a70</c>: white on EGA, colour 3 on CGA.</summary>
    Plain,

    /// <summary>Slot <c>3a76</c>: the ordinary list text.</summary>
    Normal,

    /// <summary>Slot <c>3a74</c>: the readied item.</summary>
    Readied
}

/// <summary>Text drawn at an 8 × 8 text cell, as OUT's <c>a043</c> does after <c>9fd6</c> positions the cursor.</summary>
/// <param name="Column">Text column (pixel x / 8).</param>
/// <param name="Row">Text row (pixel y / 8).</param>
/// <param name="Text">The text; it continues to the right.</param>
/// <param name="Color">The colour slot.</param>
public readonly record struct OutTextCell(int Column, int Row, string Text, OutTextColor Color);
