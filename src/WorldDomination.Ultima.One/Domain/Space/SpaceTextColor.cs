namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>SPACE's text color slots (<c>DS:5ad4</c>-<c>5ada</c>, set by <c>5f5e</c> per video adapter).</summary>
public enum SpaceTextColor
{
    /// <summary>Slot <c>5ad4</c>: white. Used for the Ztats player lines.</summary>
    Plain,

    /// <summary>Slot <c>5ad6</c>: the accent color (header glyphs).</summary>
    Accent,

    /// <summary>Slot <c>5ad8</c>: red (the readied inventory entry, low readings).</summary>
    Highlight,

    /// <summary>Slot <c>5ada</c>: the ordinary text color.</summary>
    Normal
}
