namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>Result of the player's command, before any enemy response.</summary>
public enum MondainAction
{
    Ignored, Passed, Moved, Blocked, Burned, Cancelled, Missed, Hit,
    NoGem, GemDestroyed, Unstocked, SpellFailed, SpellSucceeded, Readied,
    Refused, Informed, NoiseToggled, Unrecognized, Ztats
}
