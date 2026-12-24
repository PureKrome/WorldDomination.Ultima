namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>What one round of the plane's flight loop did (<c>3a5f-3b8f</c>).</summary>
public enum PlaneOutcome
{
    /// <summary>The plane moved one cell and flies on.</summary>
    Flying,

    /// <summary>The plane landed; the command ends through <c>0a33</c> (<c>3b6e</c>).</summary>
    Landed,

    /// <summary>The plane reached the west or north edge of a map inside the world and is back on the world map; the command ends through <c>0a33</c> (<c>243e-2488</c>).</summary>
    LeftSubMap,

    /// <summary>The world map could not be loaded, or the record not written, while leaving the map (<c>WRONG DISK</c> in the original).</summary>
    Faulted
}
