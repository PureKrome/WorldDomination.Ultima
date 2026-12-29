using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Combat;

/// <summary>
/// The monster part of one turn on the world map, in a village, town or castle (<c>0a33-0c1a</c> and, for sub-maps 1-3, <c>1016-1137</c>): every monster slot acts
/// once, a new monster may appear on the world map, and the hits the player took are turned into damage. Evidence and the address of every rule:
/// docs/ultima2/exe/ULTIMAII-combat.md. Tower and dungeon turns (sub-maps 4 and 5) are not here; see the dungeon blocker in that document.
/// The drawing, flashes and tones (<c>4b26</c>, <c>523e</c>, <c>5255</c>, <c>5eac</c>, <c>5ef2</c>, <c>5fc3</c>) are the host's.
/// </summary>
public sealed class MonsterTurn
{
    private const int XArray = 0;
    private const int YArray = 1;
    private const int HealthArray = 2;
    private const int TileArray = 3;
    private const int UnderArray = 4;
    private const int ModeArray = 5;
    private const int StepXArray = 6;
    private const int StepYArray = 7;
    private const int HighestSlot = MonsterBlock.SlotCount - 1;
    private const byte CoordinateMask = 0x3f;
    private const byte NearLimit = 3;
    private const byte MinaxNearLimit = 4;
    private const byte FleeHealth = 0x0f;
    private const byte RegenLimit = 0x10;
    private const byte SpecialChance = 0x20;
    private const byte QuarterChance = 0x40;
    private const byte DamageMask = 0x77;
    private const byte HostileMode = 1;
    private const byte FollowMode = 2;
    private const byte WanderMode = 3;
    private const byte SignBit = 0x80;
    private const byte FreeTile = 0x08;
    private const byte WaterTile = 0x00;
    private const int RuledTerrain = 6;
    private const int WanderMin = 4;
    private const int WanderMax = 0x3c;
    private const int ItemBase = 0xa0;
    private const int BootsItem = 3;
    private const int CloakItem = 4;
    private const int IdolItem = 14;
    private const int ArmourOffset = 0x2c;
    private const int HitPointsOffset = PlayerOffsets.HitPoints;
    private const int SpawnKindOffset = 0x2a;
    private const int ItemMask = 0x0f;

    private readonly OverworldState _state;
    private readonly IRandomByte _random;
    private readonly List<CombatEvent> _events = [];
    private int _attacks;
    private int _hits;
    private byte _damage;
    private bool _died;
    private bool _reachedTail;

    private MonsterTurn(OverworldState state, IRandomByte random)
    {
        _state = state;
        _random = random;
    }

    private byte[] Record => _state.PlayerBytes;

    private MonsterBlock Monsters => _state.Monsters;

    /// <summary>Runs the monster part of a turn (<c>0a33</c> after the command has cleared <c>[20]-[22]</c>) for sub-maps 0-3; sub-maps 4 and 5 are refused.</summary>
    public static MonsterTurnResult Run(OverworldState state, IRandomByte random)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.MapNumber, (byte)3);
        var turn = new MonsterTurn(state, random);
        turn.Execute();
        return new MonsterTurnResult(turn._attacks, turn._hits, turn._damage, turn._died, turn._events) { ReachedTail = turn._reachedTail };
    }

    private static byte Sign(byte value) => value == 0 ? (byte)0 : value < SignBit ? (byte)1 : (byte)0xff;

    private static byte Abs(byte value) => value < SignBit ? value : (byte)((value ^ 0xff) + 1);

    private void Execute()
    {
        if (_state.MapNumber == 0)
        {
            WorldLoop();
            Spawn();
        }
        else
        {
            TownLoop();
        }

        if (!_died)
        {
            _reachedTail = true;
            Tail();
        }
    }

    // 0a6e-0aa4: slots 31 down to 1.
    private void WorldLoop()
    {
        for (int slot = HighestSlot; slot > 0 && !_died; slot--)
        {
            byte tile = Monsters[TileArray, slot];
            if (tile == 0)
            {
                continue;
            }

            // 0a7c-0a9f: on the horse (0x22) with the step toggle's sign set, every monster but 0x48, 0x3c and 0x2c skips the turn.
            if (_state.AvatarTile == 0x22 && (_state.StepToggle & SignBit) != 0 && tile is not (0x48 or 0x3c or 0x2c))
            {
                continue;
            }

            Act(slot);
        }
    }

    // 1016-1078, 1040-1076: slots 31 down to 0, each followed by the Minax check.
    private void TownLoop()
    {
        for (int slot = HighestSlot; slot >= 0 && !_died; slot--)
        {
            if (Monsters[TileArray, slot] != 0)
            {
                byte mode = Monsters[ModeArray, slot];
                if (mode is not 0 and < SignBit)
                {
                    if (mode >= WanderMode)
                    {
                        Wander(slot);
                    }
                    else if (mode == FollowMode)
                    {
                        (byte dx, byte dy) = Offsets(slot, scaled: true);
                        Move(slot, dx, dy);
                    }
                    else
                    {
                        Act(slot);
                    }
                }
            }

            if (!_died)
            {
                MinaxCheck(slot);
            }
        }
    }

    // 4f36 (raw) and 4f11 (each difference times four, then 50d8).
    private (byte Dx, byte Dy) Offsets(int slot, bool scaled)
    {
        byte dx = (byte)(_state.X - Monsters[XArray, slot]);
        byte dy = (byte)(_state.Y - Monsters[YArray, slot]);
        return scaled ? (Sign((byte)(dx * 4)), Sign((byte)(dy * 4))) : (dx, dy);
    }

    // 0aa7-0bac.
    private void Act(int slot)
    {
        (byte dx, byte dy) = Offsets(slot, scaled: false);
        if (Abs(dx) < NearLimit && Abs(dy) < NearLimit && _random.Next() < SpecialChance)
        {
            SpecialAttack(slot);
        }

        (dx, dy) = Offsets(slot, scaled: true);
        if (Monsters[HealthArray, slot] < FleeHealth)
        {
            dx = (byte)-dx;
            dy = (byte)-dy;
        }

        if ((byte)((Monsters[XArray, slot] + dx) & CoordinateMask) != _state.X || (byte)((Monsters[YArray, slot] + dy) & CoordinateMask) != _state.Y)
        {
            Move(slot, dx, dy);
            return;
        }

        Strike(slot);
    }

    // 0ac4-0afc: the chain compares AL, which the special routines leave changed (0f12 leaves [22] + 0x40).
    private void SpecialAttack(int slot)
    {
        byte tile = Monsters[TileArray, slot];
        byte al = tile;
        switch (tile)
        {
            case 0x34:
                Special(slot, tile, itemIndex: BootsItem, value => _state.MovementBlockTimer = value);
                al = 0;
                break;
            case 0x38:
                Special(slot, tile, CloakItem, value => _state.AttackBlockTimer = value);
                al = 0;
                break;
            case 0xf8:
                _events.Add(new CombatEvent(CombatEventKind.SpecialAttack, slot, tile));
                _attacks += 2;
                _hits += 2;
                _damage = (byte)(_damage + 0x40);
                al = _damage;
                break;
            case 0x3c:
                Special(slot, tile, IdolItem, value => _state.ActionBlockTimer = value);
                al = 0;
                break;
            default:
                break;
        }

        // 0af5: after 0f12 the compare with 0x3c uses the new [22].
        if (tile == 0xf8 && al == 0x3c)
        {
            Special(slot, 0x3c, IdolItem, value => _state.ActionBlockTimer = value);
        }
    }

    // 0e70-0ec1 and its three siblings: a protective item turns the attack aside three times in four.
    private void Special(int slot, byte tile, int itemIndex, Action<byte> setTimer)
    {
        if (Record[ItemBase + itemIndex] != 0 && _random.Next() >= QuarterChance)
        {
            _events.Add(new CombatEvent(CombatEventKind.SpecialResisted, slot, tile));
            return;
        }

        _events.Add(new CombatEvent(CombatEventKind.SpecialAttack, slot, tile));
        setTimer((byte)(_random.Next() & ItemMask));
    }

    // 0b4d-0ba8.
    private void Strike(int slot)
    {
        _attacks++;
        if (Monsters[TileArray, slot] == 0xfc)
        {
            Steal(slot);
        }

        byte roll = _random.Next();
        if ((roll & SignBit) == 0 && (roll & 7) >= Record[ArmourOffset])
        {
            _hits++;
            byte value = (byte)((Monsters[HealthArray, slot] >> 2) + _damage + 1);
            _damage = _state.TerrainUnderPlayer == RuledTerrain ? (byte)(value * 2) : value;
        }
    }

    // 0fcd-1012: one chance in four to lose one of a random item; sixteen items, an empty one is skipped.
    private void Steal(int slot)
    {
        if (_random.Next() >= QuarterChance)
        {
            return;
        }

        int item = _random.Next() & ItemMask;
        byte count = Record[ItemBase + item];
        if (count == 0)
        {
            return;
        }

        Record[ItemBase + item] = Bcd.SubtractWithBorrow(count, 1, false, out _);
        _events.Add(new CombatEvent(CombatEventKind.ItemStolen, slot, Monsters[TileArray, slot], (byte)item));
    }

    // 2122-2272.
    private void Move(int slot, byte dx, byte dy)
    {
        if (Monsters[HealthArray, slot] < RegenLimit)
        {
            Monsters[HealthArray, slot]++;
        }

        byte x = Monsters[XArray, slot];
        byte y = Monsters[YArray, slot];
        byte targetX = (byte)((x + dx) & CoordinateMask);
        byte targetY = (byte)((y + dy) & CoordinateMask);
        if (Passable(slot, targetX, targetY))
        {
            Commit(slot, targetX, targetY);
            return;
        }

        if (dy != 0 && Passable(slot, x, targetY))
        {
            Commit(slot, x, targetY);
            return;
        }

        if (Passable(slot, targetX, y))
        {
            Commit(slot, targetX, y);
        }
    }

    // 2199-21fe.
    private bool Passable(int slot, byte x, byte y)
    {
        byte target = _state.Map.TileAt(x, y);
        if (_state.NegateTimeTimer != 0)
        {
            return false;
        }

        byte tile = Monsters[TileArray, slot];
        bool open;
        if (tile is 0x2c or 0x48)
        {
            open = target == WaterTile;
        }
        else if (tile < 0x78 && target == 0x5c)
        {
            open = true;
        }
        else
        {
            open = target is not (0x10 or 0x04 or 0x00) && (target < 0x14 || target == 0x70);
        }

        return open && (_state.MapNumber == 0 || (x != 0 && y != 0));
    }

    // 2201-2272: a monster never steps onto the player; otherwise it leaves the tile it stood on and takes the new one.
    private void Commit(int slot, byte x, byte y)
    {
        if (x == _state.X && y == _state.Y)
        {
            return;
        }

        _state.Map.SetTile(Monsters[XArray, slot], Monsters[YArray, slot], Monsters[UnderArray, slot]);
        Monsters[XArray, slot] = x;
        Monsters[YArray, slot] = y;
        Monsters[UnderArray, slot] = _state.Map.TileAt(x, y);
        _state.Map.SetTile(x, y, Monsters[TileArray, slot]);
    }

    // 1086-1137: mode 3 and above wander along a stored direction and change it one time in four.
    private void Wander(int slot)
    {
        byte dx = Monsters[StepXArray, slot];
        byte dy = Monsters[StepYArray, slot];
        if (_random.Next() < QuarterChance)
        {
            dx = Sign(_random.Next());
            Monsters[StepXArray, slot] = dx;
            dy = Sign(_random.Next());
            Monsters[StepYArray, slot] = dy;
        }

        byte x = (byte)((Monsters[XArray, slot] + dx) & CoordinateMask);
        byte y = (byte)((Monsters[YArray, slot] + dy) & CoordinateMask);
        if (x is < WanderMin or >= WanderMax || x == _state.X || y is < WanderMin or >= WanderMax || y == _state.Y)
        {
            return;
        }

        byte target = _state.Map.TileAt(x, y);
        if (target is 0x70 or FreeTile)
        {
            Commit(slot, x, y);
        }
    }

    // 1040-106a, 0f8e-0fcc: tile 0x40 (Minax; evidence: worker 65 pre-overwrite read, to be re-verified, see ULTIMAII-combat.md) within three cells strikes for 100 hit points.
    private void MinaxCheck(int slot)
    {
        if (Monsters[TileArray, slot] != 0x40 || Abs((byte)(Monsters[XArray, slot] - _state.X)) >= MinaxNearLimit
            || Abs((byte)(Monsters[YArray, slot] - _state.Y)) >= MinaxNearLimit)
        {
            return;
        }

        _events.Add(new CombatEvent(CombatEventKind.MinaxStrike, slot, 0x40));
        byte high = Bcd.SubtractWithBorrow(Record[HitPointsOffset], 1, false, out bool borrow);
        Record[HitPointsOffset] = high;
        if (borrow)
        {
            Die();
        }
    }

    // 0c9c-0e6d: one new monster per turn at most, only on the world map.
    private void Spawn()
    {
        int slot = HighestSlot;
        while (slot > 0 && Monsters[TileArray, slot] != 0)
        {
            slot--;
        }

        if (slot == 0)
        {
            return;
        }

        byte x = _random.Next();
        if (x >= CoordinateMask)
        {
            return;
        }

        Monsters[XArray, slot] = x;
        byte yRoll = _random.Next();
        if ((yRoll & SignBit) != 0)
        {
            return;
        }

        byte y = (byte)(yRoll & CoordinateMask);
        Monsters[YArray, slot] = y;
        byte under = _state.Map.TileAt(x, y);
        Monsters[UnderArray, slot] = under;
        Record[SpawnKindOffset]++;
        byte counter = Record[SpawnKindOffset];
        (byte tile, byte health, byte needs) = KindFor(counter);
        if (under != needs)
        {
            Record[SpawnKindOffset]--;
            return;
        }

        _state.Map.SetTile(x, y, tile);
        Monsters[TileArray, slot] = tile;
        Monsters[HealthArray, slot] = health;
        _events.Add(new CombatEvent(CombatEventKind.Spawned, slot, tile));
    }

    // 0cfe-0d41 (the lowest set bit of the new counter) and 0d44-0e6d: tile, health and the tile it needs underneath.
    private static (byte Tile, byte Health, byte Needs) KindFor(byte counter) => counter switch
    {
        0 => (0x3c, 0xff, FreeTile),
        _ => (counter & -counter) switch
        {
            0x01 => (0x30, 0x10, FreeTile),
            0x02 => (0xfc, 0x20, FreeTile),
            0x04 => (0x34, 0x40, FreeTile),
            0x08 => (0x2c, 0x40, WaterTile),
            0x10 => (0xf0, 0x80, FreeTile),
            0x20 => (0x48, 0xa0, WaterTile),
            0x40 => (0x38, 0xc0, FreeTile),
            _ => (0xf8, 0xe0, FreeTile)
        }
    };

    // 0baf-0c1a: the damage roll and the hit-point subtraction.
    private void Tail()
    {
        if (_damage == 0)
        {
            return;
        }

        _damage = (byte)(((_random.Next() & _damage & DamageMask)) + 1);
        Span<byte> hit = Record.AsSpan(HitPointsOffset, 2);
        if (!Bcd.Subtract(hit, _damage))
        {
            Die();
            return;
        }

        if (_state.MapNumber != 0)
        {
            hit[0] = Bcd.SubtractWithBorrow(hit[0], _state.MapNumber, false, out bool borrow);
            if (borrow)
            {
                Die();
            }
        }
    }

    private void Die()
    {
        _state.Die();
        _died = true;
    }
}
