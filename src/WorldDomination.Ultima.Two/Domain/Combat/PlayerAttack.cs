using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Combat;

/// <summary>
/// The <c>A</c>ttack command on the world map and in villages, towns and castles (<c>cmd_A_attack</c>, <c>2b9b-2e13</c>). The direction key (<c>2362</c>, with its time-out),
/// the swing sounds and the flashes are the host's. The tower and dungeon branch (<c>2e16-2f6c</c>, sub-maps 4 and 5) is
/// <see cref="Dungeon.DungeonAttack"/>. Evidence: docs/ultima2/exe/ULTIMAII-combat.md.
/// </summary>
public static class PlayerAttack
{
    private const int XArray = 0;
    private const int YArray = 1;
    private const int HealthArray = 2;
    private const int TileArray = 3;
    private const int UnderArray = 4;
    private const int ModeArray = 5;
    private const int HighestSlot = MonsterBlock.SlotCount - 1;
    private const int FirstSlotCount = 8;
    private const byte HostileMode = 1;
    private const byte DisplacedMode = 0x84;
    private const byte QuarterChance = 0x40;
    private const int StrengthOffset = 0x15;
    private const int AgilityOffset = 0x16;
    private const int ExperienceOffset = 0x20;
    private const int GoldOffset = 0x22;
    private const int WeaponOffset = 0x2b;
    private const int TorchOffset = 0x2e;
    private const int KeyOffset = 0x2f;
    private const int ToolOffset = 0x30;
    private const int ItemBase = 0xa0;
    private const int HelmItem = 5;
    private const int WandItem = 1;
    private const int ItemMask = 0x0f;
    private const byte GoldMask = 0x17;
    private const byte ExperienceMask = 0x03;
    private const byte KeyTile = 0x60;

    /// <summary>Attacks towards <paramref name="direction"/> (the key <c>2362</c> read).</summary>
    public static CombatStep Attack(OverworldState state, Direction direction, IRandomByte random, OriginalBugs? bugs = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.MapNumber, (byte)3);
        var events = new List<CombatEvent>();
        if (state.AttackBlockTimer != 0)
        {
            events.Add(new CombatEvent(CombatEventKind.AttackRefused));
            return new CombatStep(events);
        }

        (int dx, int dy) = direction switch
        {
            Direction.North => (0, -1),
            Direction.South => (0, 1),
            Direction.East => (1, 0),
            _ => (-1, 0)
        };
        byte targetX = (byte)(state.X + dx);
        byte targetY = (byte)(state.Y + dy);
        int slot = FindSlot(state.Monsters, targetX, targetY);
        bool found = slot != 0 || ((bugs ?? OriginalBugs.Faithful).FixAttackSlotZero && IsAt(state.Monsters, 0, targetX, targetY));

        // 2bc9-2be3: nobody there, or the swing misses; the chance is half a random byte against agility, compared as plain bytes (agility is BCD).
        if (!found || (random.Next() >> 1) >= state.PlayerBytes[AgilityOffset])
        {
            events.Add(new CombatEvent(CombatEventKind.PlayerMissed));
            return new CombatStep(events);
        }

        if (state.MapNumber != 0)
        {
            MakeHostile(state.Monsters, slot);
        }

        // 2c19-2c24: a borrow kills, so a monster whose health equals the damage survives with 0 health.
        return Resolve(state, slot, SwingDamage(state.PlayerBytes), random, events);
    }

    // 2bfb-2c0e (and 2e9f-2eb0 in a dungeon): three ADD AL,AL on the weapon, then ADC AL,[4b] (strength) adds the carry of the third doubling, then CLC and two RCR:
    // ((weapon * 8 + strength + carry) and 0xff) / 4 on plain bytes. The carry is only possible for a weapon byte of 0x20 or more, which real saves never hold.
    internal static byte SwingDamage(byte[] record)
    {
        byte weapon = record[WeaponOffset];
        return (byte)(((byte)((weapon << 3) + record[StrengthOffset] + (((weapon << 2) & 0x80) != 0 ? 1 : 0))) >> 2);
    }

    /// <summary>Adds the gold and experience of a kill, both BCD bytes, to the record (<c>2dd9-2e03</c>, <c>2f21-2f5e</c>).</summary>
    internal static void AddReward(byte[] record, byte gold, byte experience)
    {
        record[GoldOffset + 1] = BcdSum.Add(record[GoldOffset + 1], gold, false, out bool carry);
        record[GoldOffset] = BcdSum.Add(record[GoldOffset], 0, carry, out _);
        record[ExperienceOffset + 1] = BcdSum.Add(record[ExperienceOffset + 1], experience, false, out carry);
        record[ExperienceOffset] = BcdSum.Add(record[ExperienceOffset], 0, carry, out _);
    }

    /// <summary>
    /// 2c19-2c8f and 2ca4-2e06: the damage is taken from the monster's health; a monster that cannot take it dies and pays its reward. Shared with the ship's guns
    /// (<see cref="ShipFire"/>, <c>3619</c> jumps here with the damage in <c>[1f]</c>).
    /// </summary>
    internal static CombatStep Resolve(OverworldState state, int slot, byte damage, IRandomByte random, List<CombatEvent> events)
    {
        byte health = state.Monsters[HealthArray, slot];
        byte tile = state.Monsters[TileArray, slot];
        if (health >= damage)
        {
            state.Monsters[HealthArray, slot] = (byte)(health - damage);
            events.Add(new CombatEvent(CombatEventKind.MonsterHit, slot, tile));
            if (tile == 0x40)
            {
                Displace(state, slot);
                events.Add(new CombatEvent(CombatEventKind.MinaxDisplaced, slot, tile));
            }

            return new CombatStep(events);
        }

        Kill(state, slot, tile, random, events);
        return new CombatStep(events);
    }

    /// <summary>The slot search <c>23e6</c>: the highest slot in use at (<paramref name="x"/>, <paramref name="y"/>), or 0. The original never compares <paramref name="level"/> (bugs row 26); null leaves it out.</summary>
    internal static int FindSlot(MonsterBlock monsters, byte x, byte y, byte? level = null)
    {
        for (int slot = HighestSlot; slot > 0; slot--)
        {
            if (monsters[TileArray, slot] != 0 && monsters[XArray, slot] == x && monsters[YArray, slot] == y
                && (level is null || monsters[DungeonMonsters.Level, slot] == level))
            {
                return slot;
            }
        }

        return 0;
    }

    // Bugs row 27: the search 23e6 stops at slot 1, so slot 0 is only reachable with the fix.
    private static bool IsAt(MonsterBlock monsters, int slot, byte x, byte y) =>
        monsters[TileArray, slot] != 0 && monsters[XArray, slot] == x && monsters[YArray, slot] == y;

    // 113a-115d: in a sub-map the first eight slots and the slot hit turn hostile.
    private static void MakeHostile(MonsterBlock monsters, int slot)
    {
        for (int i = 0; i < FirstSlotCount; i++)
        {
            monsters[ModeArray, i] = HostileMode;
        }

        monsters[ModeArray, slot] = HostileMode;
    }

    // 2c38-2c8f: a struck Minax that lives is put back on the cell it stood on and moves to the cell with x and y swapped.
    private static void Displace(OverworldState state, int slot)
    {
        MonsterBlock monsters = state.Monsters;
        byte oldX = monsters[XArray, slot];
        byte oldY = monsters[YArray, slot];
        state.Map.SetTile(oldX, oldY, monsters[UnderArray, slot]);
        monsters[YArray, slot] = oldX;
        monsters[XArray, slot] = oldY;
        state.Map.SetTile(oldY, oldX, monsters[TileArray, slot]);
        monsters[ModeArray, slot] = DisplacedMode;
    }

    // 2ca4-2e06.
    private static void Kill(OverworldState state, int slot, byte tile, IRandomByte random, List<CombatEvent> events)
    {
        MonsterBlock monsters = state.Monsters;
        byte[] record = state.PlayerBytes;
        state.Map.SetTile(monsters[XArray, slot], monsters[YArray, slot], monsters[UnderArray, slot]);
        if (tile == 0x40)
        {
            events.Add(new CombatEvent(CombatEventKind.MinaxKilled, slot, tile));
            return;
        }

        switch (tile)
        {
            case KeyTile:
                record[KeyOffset] = BcdSum.Add(record[KeyOffset], 2, false, out _);
                break;
            case 0xfc:
                if (random.Next() < QuarterChance)
                {
                    record[ToolOffset] = BcdSum.Add(record[ToolOffset], 1, false, out _);
                }

                int found = random.Next() & ItemMask;
                if (found != 0)
                {
                    record[ItemBase + found] = BcdSum.Add(record[ItemBase + found], 1, false, out _);
                }

                break;
            case 0xf0:
                if (random.Next() < QuarterChance)
                {
                    record[ItemBase + HelmItem] = BcdSum.Add(record[ItemBase + HelmItem], 1, false, out _);
                }

                record[TorchOffset] = BcdSum.Add((byte)((random.Next() & ExperienceMask) + 1), record[TorchOffset], false, out _);
                break;
            case 0xf8:
                int wand = WandItem + (random.Next() & 1);
                record[ItemBase + wand] = BcdSum.Add(record[ItemBase + wand], 1, false, out _);
                break;
            default:
                break;
        }

        for (int array = 0; array < UnderArray + 1; array++)
        {
            monsters[array, slot] = 0;
        }

        byte gold = (byte)((random.Next() & GoldMask) | 1);
        byte experience = (byte)((random.Next() & ExperienceMask) + 1);
        AddReward(record, gold, experience);
        events.Add(new CombatEvent(CombatEventKind.MonsterKilled, slot, tile, gold, experience));
    }
}

/// <summary>The result of one player combat command: what happened, in order.</summary>
/// <param name="Events">The events, in the order the original prints them.</param>
public sealed record CombatStep(IReadOnlyList<CombatEvent> Events);
