namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>How a <see cref="SpaceFlight"/> ended.</summary>
public enum SpaceEnd
{
    /// <summary>Still flying.</summary>
    None,

    /// <summary>
    /// The ship landed on <see cref="SpaceFlight.Landing"/>. The map file family and era are set as <c>71cb-723e</c> set them.
    /// </summary>
    Landed,

    /// <summary>
    /// <c>YOU HAVE EXPLODED!</c> (<c>6a54-6a77</c>): the armour is below REFLECT when the ship leaves. The original prints the text and waits in a jump to itself;
    /// the port ends the flight (a hang is always fixed, decision U2-01) and leaves the character as the launch saved it.
    /// </summary>
    Exploded,

    /// <summary>
    /// <c>YOU HIT THE SUN!</c> (<c>7046-7060</c>): all three coordinates are 4. The original clears the screen and waits in a jump to itself; the port ends the flight.
    /// </summary>
    HitTheSun
}
