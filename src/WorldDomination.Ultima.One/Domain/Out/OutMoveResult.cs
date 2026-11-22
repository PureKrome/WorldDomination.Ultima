namespace WorldDomination.Ultima.One.Domain.Out;

public enum OutMoveResult
{
    Moved,
    Monster,
    Mountains,
    Water,
    Woods,
    FrigateNeedsWater,
    RaftNeedsWater,
    CannotMoveOnLand,
    /// <summary>An interior tile or actor blocked the step.</summary>
    InteriorBlocked,
    /// <summary>The step crossed an interior boundary and returned outdoors.</summary>
    ExitedInterior,
    /// <summary>OUT is not accepting movement commands.</summary>
    Unavailable
}
