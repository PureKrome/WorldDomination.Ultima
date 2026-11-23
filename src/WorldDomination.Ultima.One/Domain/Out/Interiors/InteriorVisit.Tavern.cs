namespace WorldDomination.Ultima.One.Domain.Out.Interiors;

internal sealed partial class InteriorVisit
{
    /// <summary>DS:ad48, cleared at town entry (4e69) and incremented for every drink (62ee).</summary>
    internal int Drinks { get; set; }

    // 619c: any of the eight neighbours holds a courtier (616f compares 2355 with 0x32); 2355 never sees the player here.
    internal bool CourtierAdjacent() =>
        IsCourtier(1, 1) || IsCourtier(1, 0) || IsCourtier(1, -1) ||
        IsCourtier(0, 1) || IsCourtier(0, -1) ||
        IsCourtier(-1, 1) || IsCourtier(-1, 0) || IsCourtier(-1, -1);

    private bool IsCourtier(int dx, int dy) => ActorAt(Position.X + dx, Position.Y + dy) == Courtier;
}
