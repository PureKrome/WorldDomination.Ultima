using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.Domain.Combat;

/// <summary>
/// One speaker routine the original calls, in call order, with the flash it draws before it and removes after it (null when it draws none). The original busy-waits for the
/// routine, so the flash shows for as long as the routine's busy time (<c>SpeakerTimeline.TotalMicroseconds</c>).
/// </summary>
public readonly record struct CombatCue(SpeakerSound Sound, ScreenFlash? Flash = null);

/// <summary>The sounds and flashes of combat in the original's call order (docs/ultima2/exe/ULTIMAII-sound.md "Call sites", docs/ultima2/exe/ULTIMAII-combat.md "Flashes").</summary>
public static class CombatCues
{
    /// <summary>
    /// The monsters' turn on maps 0 to 3: each special attack and Minax's strike as they happen in the monster loop (<c>0e84-0f5f</c>, <c>0fb2-0fb8</c>), then, when the turn reaches
    /// its tail, a swing for every attack and, for the first <see cref="MonsterTurnResult.Hits"/> of them, the disc on the player around <c>5ef2</c> (<c>0bb2-0bcf</c>).
    /// </summary>
    public static IReadOnlyList<CombatCue> ForMonsterTurn(MonsterTurnResult turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        var cues = new List<CombatCue>();
        foreach (var e in turn.Events)
        {
            if (e.Kind is CombatEventKind.SpecialAttack or CombatEventKind.SpecialResisted)
            {
                cues.Add(new CombatCue(SpeakerSound.Sweep5fc3, ScreenFlash.Inversion));
            }
            else if (e.Kind == CombatEventKind.MinaxStrike)
            {
                cues.Add(new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.PlayerDisc));
            }
        }

        if (!turn.ReachedTail)
        {
            return cues;
        }

        for (int attack = 0; attack < turn.Attacks; attack++)
        {
            cues.Add(new CombatCue(SpeakerSound.Sweep5eac));
            if (attack < turn.Hits)
            {
                cues.Add(new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.PlayerDisc));
            }
        }

        return cues;
    }

    /// <summary>
    /// The player's swing (<c>A</c>, <c>F</c>) on maps 0 to 3: the swing's sound, then on a hit the disc on the target cell around the hit sound (<c>2be6</c>-<c>2c2a</c>, <c>360b</c>-<c>2c2a</c>;
    /// it is taken away at the end of the strike, <c>2c2a</c> or <c>2e03</c>), then for a surviving Minax the inversion around <c>5fa6</c> (<c>2c38-2c3e</c>).
    /// </summary>
    /// <param name="direction">The direction asked for, which fixes the disc's cell; null (the tower and dungeon attack, <c>2e96-2e9c</c>, reached only on a hit) draws the disc on the player's cell: an owner-approved deviation (U2-G12), the original's cell is stale scratch bytes <c>[19]</c>/<c>[1a]</c>.</param>
    public static IReadOnlyList<CombatCue> ForStrike(SpeakerSound swing, SpeakerSound hit, Direction? direction, IReadOnlyList<CombatEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        var cues = new List<CombatCue> { new(swing) };
        if (events.Any(e => e.Kind is CombatEventKind.MonsterHit or CombatEventKind.MonsterKilled or CombatEventKind.MinaxKilled))
        {
            cues.Add(new CombatCue(hit, direction is Direction d ? ScreenFlash.DiscToward(d) : ScreenFlash.PlayerDisc));
        }

        if (events.Any(e => e.Kind == CombatEventKind.MinaxDisplaced))
        {
            cues.Add(new CombatCue(SpeakerSound.Sweep5fa6, ScreenFlash.Inversion));
        }

        return cues;
    }

    /// <summary>The ring field (<c>24da</c>, <c>2506-250c</c>): crossed with the ring sounds only; burned draws the disc on the player (<c>[19]</c> and <c>[1a]</c> are cleared first).</summary>
    public static CombatCue ForRingField(bool burned) => new(SpeakerSound.Sweep5ef2, burned ? ScreenFlash.PlayerDisc : null);

    /// <summary>A monster's swing in a tower or dungeon: <c>5eac</c>; a hit is the inversion of the view around <c>5ef2</c> (<c>1354-136e</c>).</summary>
    public static CombatCue ForDungeonEvent(DungeonEventKind kind) => kind switch
    {
        DungeonEventKind.Attacked => new CombatCue(SpeakerSound.Sweep5eac),
        _ => new CombatCue(SpeakerSound.Sweep5ef2, ScreenFlash.Inversion)
    };
}
