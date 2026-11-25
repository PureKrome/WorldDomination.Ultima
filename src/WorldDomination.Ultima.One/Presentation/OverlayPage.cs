namespace WorldDomination.Ultima.One.Presentation;

/// <summary>The pages of the in-game overlay.</summary>
public enum OverlayPage
{
    /// <summary>The options (the page the overlay opens on).</summary>
    Options,

    /// <summary>The "Save slots" details page (auto-decision #163).</summary>
    SaveSlots,

    /// <summary>The "Dungeon map" page (auto-decision #164), available when the <c>dungeonMap</c> option is on.</summary>
    DungeonMap,

    /// <summary>The "Quest log" page (auto-decision #164), available when the <c>questLog</c> option is on.</summary>
    QuestLog,

    /// <summary>The "Edit character" page (U1-18, #165), only while OUT runs with a character loaded.</summary>
    EditCharacter,

    /// <summary>The "Creation info" page (enhancement 4, #175), only while GEN is creating a character and the <c>creationInfo</c> option is on.</summary>
    CreationInfo
}
