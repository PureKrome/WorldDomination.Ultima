namespace WorldDomination.Ultima.Two.Domain.Bugs;

/// <summary>
/// One switch per original <c>ULTIMAII.EXE</c> bug that is ported faithfully by default and can be fixed by choice (U2-01 in docs/ultima2/decisions.md). Every switch
/// defaults to false: the original behaviour. Bugs that crash or hang the game have no switch because they are always fixed, and reads outside a table that would
/// expose EXE code or other buffers are always refused; both classes are listed in docs/ultima2/bugs_and_differences.md. The settings UI that sets these belongs to a later
/// U2 host project.
/// </summary>
public sealed record OriginalBugs
{
    /// <summary>The original behaviour for every switch.</summary>
    public static OriginalBugs Faithful { get; } = new();

    /// <summary>
    /// Bugs row 8 (<c>5929</c>): when true, a wrong key at the TYPE step only waits again; when false, it also subtracts <c>'1'</c> from the race byte again
    /// (<c>5879</c>), shifting the saved race by 0x31 per wrong key.
    /// </summary>
    public bool FixRaceShift { get; init; }

    /// <summary>
    /// Bugs row 9 (<c>5995</c>): when true, Backspace in the name clears name byte 0 too; when false, byte 0 keeps the first letter of the earlier attempt.
    /// </summary>
    public bool FixNameFirstByte { get; init; }

    /// <summary>
    /// Bugs row 16 (<c>181a</c>, <c>19a4</c>, <c>1abb</c>, <c>1e44</c>, <c>1f6a</c>): when true, a shop purchase leaves a counter (food hundreds, armour, weapons, spell charges) at 99 when
    /// it is full; when false, the decimal add drops its carry and 99 wraps to 00 (or 04 for five spell charges).
    /// </summary>
    public bool FixShopCounterWrap { get; init; }

    /// <summary>
    /// Bugs row 17 (<c>1876</c>): when true, a female cleric (any sex byte but <c>M</c>, the rule of <c>505f</c>) is greeted as <c>SISTER</c>; when false, the greeting tests the sex byte against 1,
    /// which character creation never stores (it stores <c>M</c> or <c>F</c>), so the greeting is always <c>BROTHER</c>.
    /// </summary>
    public bool FixClericSisterTitle { get; init; }

    /// <summary>
    /// Bugs row 15 (<c>1647-164c</c>): when true, a pub purchase uses the roll the original computes (<c>random_byte and 3</c>, so gossip 0-3) instead of throwing it away; when false, the
    /// roll is overwritten by 1 (<c>MOV AL,1</c>) and every purchase gets gossip 1. Which gossip the roll was meant to pick is not in the evidence, so the fix uses the roll as the
    /// gossip index the tip path uses (<c>[25]</c>); owner decision pending.
    /// </summary>
    public bool FixPubBuyGossipRoll { get; init; }

    /// <summary>
    /// Bugs row 22 (<c>1371-1382</c>): when true, the two decimal parts of a tower or dungeon monster's hit are added as decimals; when false, they are added in binary
    /// (<c>ADC</c> with no <c>DAA</c>), and the decimal subtraction from the hit points can then leave digits that are not 0-9.
    /// </summary>
    public bool FixDungeonDamageSum { get; init; }

    /// <summary>
    /// Bugs row 23 (<c>147f-152b</c>): when true, no monster appears on the player's cell; when false, the spawn does not look at the player's position, and a monster that appears there
    /// never strikes while the player stays.
    /// </summary>
    public bool FixDungeonSpawnOnPlayer { get; init; }

    /// <summary>
    /// Bugs row 24 (<c>115e-12d8</c>): when true, the paralysis and negate-time countdowns <c>[26a]</c>-<c>[26c]</c> lose 1 after each tower or dungeon turn; when false, they stay as
    /// they were until the player is back outside (the loop never reaches the tail at <c>0c33-0c5b</c>).
    /// </summary>
    public bool FixDungeonFrozenTimers { get; init; }

    /// <summary>
    /// Bugs row 25 (<c>3224-326f</c>): when true, the two ladder spells test the cell the player arrives on; when false, they test the cell behind the player on the new
    /// level, so the player can arrive inside a wall or be refused for no visible reason.
    /// </summary>
    public bool FixDungeonLadderSpell { get; init; }

    /// <summary>
    /// Bugs row 26 (<c>23e6</c>, called at <c>3c47</c>): when true, <c>O</c>ffer in a tower or dungeon finds only a monster on the player's level; when false, a monster at that x and y on any
    /// level takes the gold.
    /// </summary>
    public bool FixDungeonOfferLevel { get; init; }

    /// <summary>
    /// Bugs row 27 (<c>23e6</c>, called at <c>2bc9</c>): when true, <c>A</c>ttack on the world and in villages, towns and castles can hit the monster in slot 0; when false, the slot search
    /// stops at slot 1, so a monster in slot 0 (a balron at the start of Minax's map) can strike the player but never be struck back.
    /// </summary>
    public bool FixAttackSlotZero { get; init; }
}
