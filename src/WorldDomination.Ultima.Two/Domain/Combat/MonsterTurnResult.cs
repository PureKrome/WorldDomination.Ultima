namespace WorldDomination.Ultima.Two.Domain.Combat;

/// <summary>The outcome of the monster part of one turn (<c>0a6e-0c1a</c>).</summary>
/// <param name="Attacks">The number of monster attacks on the player (<c>[20]</c>, <c>0b4d</c>, <c>0f2e</c>).</param>
/// <param name="Hits">The number of attacks that were hits (<c>[21]</c>); the host plays one hit flash per hit (<c>0bb2-0bcf</c>).</param>
/// <param name="Damage">The damage roll that was taken off the hit points (BCD, <c>0bd8-0bf0</c>); 0 when none.</param>
/// <param name="Died">True when the hit points ran out (<c>0c62</c>); the record is already cleared like <c>player_dies</c>.</param>
/// <param name="Events">What happened, in order.</param>
public sealed record MonsterTurnResult(int Attacks, int Hits, byte Damage, bool Died, IReadOnlyList<CombatEvent> Events)
{
    /// <summary>
    /// True when the monsters finished without killing the player, so the turn reached its tail (<c>0baf</c>), where the attacks are sounded and flashed (<c>0bb2-0bcf</c>).
    /// </summary>
    public bool ReachedTail { get; init; }
}
