using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Combat;

/// <summary>
/// F)ire, the ship's guns (<c>cmd_F_fire</c>, <c>35c1-361b</c>). Only a ship (the avatar tile <c>[13]</c> is <c>0x24</c>) can fire; the shot reaches the one cell next to the
/// ship in the chosen direction (<c>23e6</c>: position plus the direction step, nothing further). Unlike A)ttack there is no refusal timer, no hit roll and no hostile
/// switch: a monster on that cell takes <c>random or 0x20</c> hit points and the same death and reward rules apply (<c>3619</c> jumps to <c>2c19</c>). The texts, the two
/// tone sweeps (<c>5eac</c>, <c>5ed7</c>) and the direction key (<c>2362</c>) are the host's. Evidence: docs/ultima2/exe/ULTIMAII-combat.md.
/// </summary>
public static class ShipFire
{
    private const byte ShipTile = 0x24;
    private const byte ShotDamageBit = 0x20;

    /// <summary>Whether the avatar is a ship (<c>[13]</c>): any other terrain answers "WHAT?" (<c>35c9-35d0</c>).</summary>
    public static bool CanFire(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.AvatarTile == ShipTile;
    }

    /// <summary>Fires towards <paramref name="direction"/> (the key <c>2362</c> read). The caller checks <see cref="CanFire"/> first.</summary>
    public static CombatStep Fire(OverworldState state, Direction direction, IRandomByte random)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.MapNumber, (byte)3);
        var events = new List<CombatEvent>();
        (int dx, int dy) = direction switch
        {
            Direction.North => (0, -1),
            Direction.South => (0, 1),
            Direction.East => (1, 0),
            _ => (-1, 0)
        };
        int slot = PlayerAttack.FindSlot(state.Monsters, (byte)(state.X + dx), (byte)(state.Y + dy));
        if (slot == 0)
        {
            events.Add(new CombatEvent(CombatEventKind.PlayerMissed));
            return new CombatStep(events);
        }

        byte damage = (byte)(random.Next() | ShotDamageBit);
        return PlayerAttack.Resolve(state, slot, damage, random, events);
    }
}
