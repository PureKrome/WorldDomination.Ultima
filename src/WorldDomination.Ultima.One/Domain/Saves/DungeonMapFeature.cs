namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>What the dungeon map remembers about one cell: the fixed features only (U1-15, enhancements 6).</summary>
public enum DungeonMapFeature : byte
{
    /// <summary>Never drawn in a first-person view.</summary>
    Unseen,

    /// <summary>Open floor. Force fields, chests, coffins and monsters are not remembered, so a cell holding one shows as open.</summary>
    Open,

    /// <summary>A wall. A secret door not yet found is drawn as a wall by the game and is remembered as one.</summary>
    Wall,

    /// <summary>A door, including a secret door once it has been found.</summary>
    Door,

    /// <summary>A ladder up.</summary>
    LadderUp,

    /// <summary>A ladder down.</summary>
    LadderDown
}
