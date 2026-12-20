namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>Why a world operation could not run: a game file the original would prompt for (<c>WRONG DISK</c>) or a record the lookups cannot serve.</summary>
public enum OverworldFaultKind
{
    /// <summary>A file could not be read (missing or too short).</summary>
    FileUnreadable,

    /// <summary>A file could not be written (missing; the original opens, never creates).</summary>
    FileUnwritable,

    /// <summary>The era or gate position in the record points past the gate table.</summary>
    GateOutOfRange,

    /// <summary>A coordinate in the record (parked rocket, or the player at a gate) addresses a byte past the end of the map.</summary>
    PositionOutOfMap
}

/// <summary>An expected failure of a world operation, returned instead of thrown.</summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="FileName">The file involved, or empty.</param>
public sealed record OverworldFault(OverworldFaultKind Kind, string FileName);
