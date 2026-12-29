namespace WorldDomination.Ultima.Two.Domain.Combat;

/// <summary>What happened during a combat step, in order, for the host to show. Texts, flashes and sounds are the host's; the addresses are in docs/ultima2/exe/ULTIMAII-combat.md.</summary>
public enum CombatEventKind
{
    /// <summary>A monster appeared in a free slot (<c>0d44-0e6d</c>); <see cref="CombatEvent.Tile"/> is its tile.</summary>
    Spawned,

    /// <summary>A monster used its special attack on the player (<c>0e70</c>, <c>0ec2</c>, <c>0f12</c>, <c>0f48</c>); the effect is already applied.</summary>
    SpecialAttack,

    /// <summary>The player's protective item turned the special attack aside (<c>0e9b</c>, <c>0eed</c>, <c>0f70</c>); a text is shown and no timer is set.</summary>
    SpecialResisted,

    /// <summary>A monster stole an item (<c>0fcd-0ff5</c>); <see cref="CombatEvent.Value"/> is the item index.</summary>
    ItemStolen,

    /// <summary>Minax (tile 0x40) within three cells struck the player for 100 hit points (<c>0f8e-0fc9</c>).</summary>
    MinaxStrike,

    /// <summary>The player killed a monster (<c>2ca4-2e03</c>); <see cref="CombatEvent.Tile"/> is its tile, <see cref="CombatEvent.Value"/> the gold and <see cref="CombatEvent.Experience"/> the experience gained.</summary>
    MonsterKilled,

    /// <summary>The player hit a monster that survived (<c>2c26</c>).</summary>
    MonsterHit,

    /// <summary>The player's swing missed, or there was nobody there (<c>2e09</c>).</summary>
    PlayerMissed,

    /// <summary>The player cannot attack while the paralysis countdown <c>[26c]</c> runs (<c>2ba6</c>).</summary>
    AttackRefused,

    /// <summary>Minax was struck and survived: it jumps to the transposed cell and stops acting (<c>2c38-2c8f</c>).</summary>
    MinaxDisplaced,

    /// <summary>Minax (tile 0x40) was killed. The original then runs the <c>72a0</c> sequence (<c>MinaxDeath.Run</c>, run by the host); nothing else is done.</summary>
    MinaxKilled
}

/// <summary>
/// One thing that happened; <see cref="Slot"/> is the monster slot (0 when none). <see cref="Experience"/> is the experience a kill gave, a BCD byte like the gold in <see cref="Value"/>.
/// </summary>
public readonly record struct CombatEvent(CombatEventKind Kind, int Slot = 0, byte Tile = 0, byte Value = 0, byte Experience = 0);
