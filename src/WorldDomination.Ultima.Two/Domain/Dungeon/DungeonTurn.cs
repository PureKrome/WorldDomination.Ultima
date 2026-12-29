using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;
using Bcd = WorldDomination.Ultima.Two.Domain.Overworld.Bcd;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The part of a tower or dungeon turn that follows every command (<c>115e-12d5</c>, the same code for maps 4 and 5): monsters appear, each monster moves or
/// strikes, the torch burns and food is eaten. The host draws the view (<c>6000</c>) and the status after it. The world and town tail (<c>0c1c</c>) does not run
/// here, so the countdowns <c>[26a]</c>-<c>[26c]</c> do not move in a tower or dungeon. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-engine.md.
/// </summary>
public sealed class DungeonTurn
{
    /// <summary>The text at <c>129c</c>.</summary>
    public const string Dark = "IT'S DARK!";

    /// <summary>The text at <c>12b4</c>.</summary>
    public const string BurnedOut = "TORCH BURNED OUT!";

    /// <summary>The text at <c>13b2</c>.</summary>
    public const string BlownOut = "YOUR TORCH IS BLOWN OUT!";

    /// <summary>The text at <c>13da</c>.</summary>
    public const string Gremlin = "A GREMLIN STOLE SOME FOOD!";

    /// <summary>The text at <c>1411</c>.</summary>
    public const string Magic = "YOU FEEL A STRONG MAGIC!";

    private const int XArray = 0;
    private const int YArray = 1;
    private const int HealthArray = 2;
    private const int KindArray = 3;
    private const int LevelArray = 4;
    private const int HighestSlot = MonsterBlock.SlotCount - 1;
    private const byte NotOnThisLevel = 0xff;
    private const byte FleeHealth = 0x0f;
    private const byte SpecialChance = 0x40;
    private const byte TorchMonster = 2;
    private const byte GremlinMonster = 5;
    private const byte MagicMonster = 7;
    private const byte SignBit = 0x80;
    private const byte DamageMask = 0x77;
    private const byte SevenMask = 0x07;
    private const byte WallMask = 0x7f;
    private const byte FoodPerTurn = 0x10;
    private const int FoodLength = 3;
    private const int HealthBase = 0x10;

    private readonly OverworldState _state;
    private readonly DungeonMap _cells;
    private readonly IRandomByte _random;
    private readonly OriginalBugs _bugs;
    private readonly List<DungeonEvent> _events = [];
    private bool _died;

    private DungeonTurn(OverworldState state, IRandomByte random, OriginalBugs bugs)
    {
        _state = state;
        _cells = DungeonState.Cells(state);
        _random = random;
        _bugs = bugs;
    }

    private MonsterBlock Monsters => _state.Monsters;

    private byte[] Record => _state.PlayerBytes;

    /// <summary>Runs the turn that follows a command.</summary>
    public static DungeonTurnResult Run(OverworldState state, IRandomByte random, OriginalBugs? bugs = null)
    {
        DungeonState.ThrowIfNotInside(state);
        ArgumentNullException.ThrowIfNull(random);
        var turn = new DungeonTurn(state, random, bugs ?? OriginalBugs.Faithful);
        turn.Spawn();
        turn.MonsterLoop();
        var light = DungeonLight.Lit;
        bool reachedTorch = !turn._died;
        if (reachedTorch)
        {
            light = turn.BurnTorch();
            turn.EatFood();
            turn.CountDownTimers();
        }

        return new DungeonTurnResult(light, turn._died, turn._events) { ReachedTorch = reachedTorch };
    }

    private static byte Sign(byte difference) => difference == 0 ? (byte)0 : difference < SignBit ? (byte)1 : (byte)0xff;

    // 147f-152b: every empty slot, 31 down to 1, gets one try; the level of slot n is n / 2.
    private void Spawn()
    {
        for (int slot = HighestSlot; slot > 0; slot--)
        {
            if (Monsters[KindArray, slot] != 0)
            {
                continue;
            }

            byte x = (byte)(((_random.Next() & SevenMask) << 1) | 1);
            Monsters[XArray, slot] = x;
            byte y = (byte)(((_random.Next() & SevenMask) << 1) | 1);
            Monsters[YArray, slot] = y;
            byte level = (byte)(slot >> 1);
            Monsters[LevelArray, slot] = level;
            bool onPlayer = level == _state.DungeonLevel && x == _state.X && y == _state.Y;
            if (_cells.CellAt(level, x, y) != 0 || (_bugs.FixDungeonSpawnOnPlayer && onPlayer))
            {
                continue;
            }

            int pick = _random.Next() & SevenMask;
            if (pick == SevenMask || pick * 2 > level)
            {
                continue;
            }

            byte kind = (byte)(pick + 1);
            Monsters[KindArray, slot] = kind;
            Monsters[HealthArray, slot] = (byte)((((kind * 2) + level) * 8) | HealthBase);
            _cells.SetCell(level, x, y, (byte)(_cells.CellAt(level, x, y) | kind));
            _events.Add(new DungeonEvent(DungeonEventKind.Spawned, slot, kind));
        }
    }

    // 1164-128e: slots 31 down to 1.
    private void MonsterLoop()
    {
        for (int slot = HighestSlot; slot > 0 && !_died; slot--)
        {
            if (Monsters[KindArray, slot] != 0)
            {
                Act(slot);
            }
        }
    }

    // 1194-128e: one step towards the player (away when nearly dead), x first, then y.
    private void Act(int slot)
    {
        byte stepX = Sign((byte)(_state.X - Monsters[XArray, slot]));
        byte stepY = Sign((byte)(_state.Y - Monsters[YArray, slot]));
        if (Monsters[HealthArray, slot] < FleeHealth)
        {
            stepX = (byte)(0 - stepX);
            stepY = (byte)(0 - stepY);
        }

        byte x = Monsters[XArray, slot];
        byte y = Monsters[YArray, slot];
        if (stepX != 0 && TryStep(slot, (byte)(x + stepX), y))
        {
            return;
        }

        if (stepY != 0)
        {
            TryStep(slot, x, (byte)(y + stepY));
        }
    }

    // 11cc-122d: true when the monster is done for this turn; false when the other axis may still be tried.
    private bool TryStep(int slot, byte x, byte y)
    {
        if (x == _state.X && y == _state.Y)
        {
            Strike(slot);
            return true;
        }

        byte level = Monsters[LevelArray, slot];
        byte cell = level == _state.DungeonLevel ? _cells.CellAt(level, x, y) : NotOnThisLevel;
        if (cell == NotOnThisLevel || (cell != 0 && (cell & WallMask) == 0))
        {
            return false;
        }

        // 122d: a cell with a monster number ends the monster's turn without moving; doors, ladders and every solid byte but 0x80 and 0xff are walked into.
        if ((cell & SevenMask) == 0)
        {
            Move(slot, level, x, y);
        }

        return true;
    }

    // 1238-128c: the monster number leaves the old cell and is written into the new one; the terrain stays.
    private void Move(int slot, byte level, byte x, byte y)
    {
        byte fromX = Monsters[XArray, slot];
        byte fromY = Monsters[YArray, slot];
        _cells.SetCell(level, fromX, fromY, (byte)(_cells.CellAt(level, fromX, fromY) & DungeonCell.TerrainMask));
        Monsters[XArray, slot] = x;
        Monsters[YArray, slot] = y;
        _cells.SetCell(level, x, y, (byte)(_cells.CellAt(level, x, y) | Monsters[KindArray, slot]));
    }

    // 1308-13a8: the random byte is drawn before the level is looked at.
    private void Strike(int slot)
    {
        bool special = _random.Next() < SpecialChance;
        if (Monsters[LevelArray, slot] != _state.DungeonLevel)
        {
            return;
        }

        if (special)
        {
            switch (Monsters[KindArray, slot])
            {
                case TorchMonster:
                    BlowOutTorch(slot);
                    return;
                case GremlinMonster:
                    StealFood(slot);
                    return;
                case MagicMonster:
                    _state.ActionBlockTimer = (byte)(_random.Next() & SevenMask);
                    _events.Add(new DungeonEvent(DungeonEventKind.StrongMagic, slot, _state.ActionBlockTimer));
                    return;
            }
        }

        _events.Add(new DungeonEvent(DungeonEventKind.Attacked, slot));
        byte roll = _random.Next();
        if (roll >= SignBit || (roll & SevenMask) < Record[PlayerOffsets.WornArmour])
        {
            return;
        }

        TakeDamage(slot, (byte)(_random.Next() & DamageMask), (byte)((byte)(_state.DungeonLevel << 2) & DamageMask));
    }

    // 1371-13a4: both parts are decimal digit pairs; the original adds them in binary (bug), then subtracts the sum from the hit points with SBB/DAS.
    private void TakeDamage(int slot, byte roll, byte depth)
    {
        byte low;
        byte high = 0;
        if (_bugs.FixDungeonDamageSum)
        {
            int total = FromBcd(roll) + FromBcd(depth);
            low = (byte)((((total / 10) % 10) << 4) | (total % 10));
            high = (byte)(total / 100);
        }
        else
        {
            low = (byte)(roll + depth);
        }

        int offset = PlayerOffsets.HitPoints;
        Record[offset + 1] = Bcd.SubtractWithBorrow(Record[offset + 1], low, borrowIn: false, out bool borrow);
        Record[offset] = Bcd.SubtractWithBorrow(Record[offset], high, borrow, out borrow);
        _events.Add(new DungeonEvent(DungeonEventKind.Hit, slot, (ushort)((high << 8) | low)));
        if (borrow)
        {
            Die();
        }
    }

    private static int FromBcd(byte value) => ((value >> 4) * 10) + (value & 0x0f);

    private void BlowOutTorch(int slot)
    {
        if (_state.StepToggle == 0)
        {
            return;
        }

        _state.StepToggle = 0;
        _events.Add(new DungeonEvent(DungeonEventKind.TorchBlownOut, slot));
    }

    // 13fc-140a: one from the hundreds byte of the food.
    private void StealFood(int slot)
    {
        _events.Add(new DungeonEvent(DungeonEventKind.FoodStolen, slot));
        if (!Bcd.Subtract(Record.AsSpan(PlayerOffsets.Food, 1), 1))
        {
            Die();
        }
    }

    // 1292-12b2.
    private DungeonLight BurnTorch()
    {
        if (_state.StepToggle == 0)
        {
            return DungeonLight.Dark;
        }

        _state.StepToggle--;
        return _state.StepToggle == 0 ? DungeonLight.BurnedOut : DungeonLight.Lit;
    }

    // 12d0-12d2, consume_food (12db-1307): 0x10 from the three decimal bytes of the food.
    private void EatFood()
    {
        if (!Bcd.Subtract(Record.AsSpan(PlayerOffsets.Food, FoodLength), FoodPerTurn))
        {
            Die();
        }
    }

    // Bugs row 24: the original never reaches 0c33-0c5b from this loop; the fix runs those countdowns here ([26d] already counts at 27ea).
    private void CountDownTimers()
    {
        if (!_bugs.FixDungeonFrozenTimers || _died)
        {
            return;
        }

        _state.MovementBlockTimer = CountDown(_state.MovementBlockTimer);
        _state.AttackBlockTimer = CountDown(_state.AttackBlockTimer);
        _state.NegateTimeTimer = CountDown(_state.NegateTimeTimer);
    }

    private static byte CountDown(byte timer) => timer == 0 ? timer : (byte)(timer - 1);

    private void Die()
    {
        _died = true;
        _state.Die();
    }
}
