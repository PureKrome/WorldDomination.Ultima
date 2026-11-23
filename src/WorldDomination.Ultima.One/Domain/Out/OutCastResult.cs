namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>The outcome of C)ast outside a dungeon.</summary>
public enum OutCastResult
{
    /// <summary>The command is not supported in the current state.</summary>
    Unavailable,
    /// <summary>The spell is waiting for a direction.</summary>
    AwaitingDirection,
    /// <summary>A town or castle: "Cast -- Hmmmm... no effect!".</summary>
    NoEffect,
    /// <summary>The readied spell has no charges left.</summary>
    UsedUp,
    /// <summary>Only Magic Missile and Kill work outdoors.</summary>
    DungeonSpellOnly,
    /// <summary>Prayer raised hit points or food to 15.</summary>
    Blessed,
    /// <summary>Prayer removed a nearby monster.</summary>
    Banished,
    /// <summary>Prayer found nothing to do.</summary>
    PrayerIgnored,
    /// <summary>The direction was dismissed and the charge was returned.</summary>
    Nothing,
    /// <summary>The casting roll failed.</summary>
    Failed,
    /// <summary>The spell flew but found no target.</summary>
    NoTarget,
    /// <summary>The spell wounded a monster.</summary>
    Hit,
    /// <summary>The spell killed a monster and paid its rewards.</summary>
    Killed,
    /// <summary>The damage roll cannot finish in the original, so the spell is not resolved.</summary>
    Stalled
}
