namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>A boarded shuttle awaiting SPACE, with OUT's pre-housekeeping player snapshot.</summary>
/// <param name="Transfer">The retained adapter, slot and player record for SPACE.</param>
public sealed record OutSpaceDeparture(OutTransfer Transfer);
