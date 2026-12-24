namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>The keys the plane's flight loop tells apart (<c>3a70-3a98</c>); the host maps its keys, including the arrow keys, to these (<c>[26e]</c>-<c>[271]</c>).</summary>
public enum PlaneKey
{
    /// <summary>No key (<c>3a6e</c>) or any other key (<c>3a96</c>): the plane flies on.</summary>
    None,

    /// <summary>The north key, <c>[26e]</c>.</summary>
    North,

    /// <summary>The south key, <c>[26f]</c>.</summary>
    South,

    /// <summary>The east key, <c>[270]</c>.</summary>
    East,

    /// <summary>The west key, <c>[271]</c>.</summary>
    West,

    /// <summary><c>L</c> (<c>0x4c</c>): land here.</summary>
    Land
}
