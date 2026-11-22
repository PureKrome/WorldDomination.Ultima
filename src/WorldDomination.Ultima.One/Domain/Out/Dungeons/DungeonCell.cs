namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>OUT's dungeon terrain codes, independent of cell contents.</summary>
internal enum DungeonCell : byte
{
    /// <summary>Open passage.</summary>
    Open = 0,
    /// <summary>Solid wall.</summary>
    Wall = 1,
    /// <summary>Secret door, drawn and blocked like a wall.</summary>
    SecretDoor = 2,
    /// <summary>Visible door.</summary>
    Door = 3,
    /// <summary>Descent to the next floor.</summary>
    LadderDown = 6,
    /// <summary>Ascent to the preceding floor or overworld.</summary>
    LadderUp = 7,
    /// <summary>Barrier that blocks movement but not sight.</summary>
    Field = 8
}
