namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>The keys the flight command loop tells apart (<c>6a97-6ac9</c>); the host maps its keys, including the arrow keys, to these (<c>[26e]</c>-<c>[271]</c>).</summary>
public enum SpaceKey
{
    /// <summary>Any other key: only the heading is centred again (<c>6ac9-6ad6</c>).</summary>
    Other,

    /// <summary>The west key, <c>[271]</c>: <c>LEFT</c>.</summary>
    West,

    /// <summary>The east key, <c>[270]</c>: <c>RIGHT</c>.</summary>
    East,

    /// <summary>The north key, <c>[26e]</c>: <c>CLIMB</c>.</summary>
    North,

    /// <summary>The south key, <c>[26f]</c>: <c>DIVE</c>.</summary>
    South,

    /// <summary><c>H</c> (<c>0x48</c>): hyperwarp.</summary>
    Hyperwarp,

    /// <summary><c>L</c> (<c>0x4c</c>): request a landing.</summary>
    Land
}
