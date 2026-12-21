namespace WorldDomination.Ultima.Two.Domain.Spells;

/// <summary>What C)ast did on the world map or in a village, town or castle (<c>310b-31df</c>).</summary>
public enum SpellCastOutcome
{
    /// <summary>Neither a wand nor a staff is owned (<c>3165-3182</c>): the text and the error tone, no charge used.</summary>
    NeedWandOrStaff,

    /// <summary>No spell is readied, spell number 0 (<c>318b-318d</c>): the command ends at once.</summary>
    NothingReady,

    /// <summary>The readied spell has no charges left (<c>3198-31ad</c>): the text and the error tone, no charge used.</summary>
    NoCharge,

    /// <summary>A charge was used and the spell did nothing: every effect of the original needs a tower or a dungeon (<c>31c9-31df</c>, "-FAILED!").</summary>
    Failed
}
