namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>OUT location type at DS:8b9a. This slice supports overworld and dungeon.</summary>
public enum OutZone
{
    /// <summary>The surface world.</summary>
    Overworld,
    /// <summary>A town interior.</summary>
    Town,
    /// <summary>A castle interior.</summary>
    Castle,
    /// <summary>A dungeon interior.</summary>
    Dungeon
}
