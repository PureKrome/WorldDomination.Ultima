namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>What the dungeon map remembers about one cell: the fixed features only (U1-15, enhancements 6).</summary>
public enum DungeonMapFeature : byte
{
    /// <summary>Never drawn in a first-person view.</summary>
    Unseen,

    /// <summary>Open floor. Chests, coffins and monsters are not remembered, so a cell holding one shows as open.</summary>
    Open,

    /// <summary>A wall.</summary>
    Wall,

    /// <summary>A door (an ordinary one; a secret door once found is <see cref="FoundSecretDoor"/>).</summary>
    Door,

    /// <summary>A ladder up.</summary>
    LadderUp,

    /// <summary>A ladder down.</summary>
    LadderDown,

    /// <summary>A secret door not yet found: the game draws it as a wall, and the map shows it as one unless the map reveals hidden things.</summary>
    SecretDoor,

    /// <summary>A secret door found with the I command during this visit; it is hidden again when the level is left or generated again, as the game hides it (#183).</summary>
    FoundSecretDoor,

    /// <summary>A force field (cell type 8), as the view draws it: the Destroy spell clears one and Create makes one, and a level generated again
    /// has its fields back (#187).</summary>
    ForceField
}
