using WorldDomination.Ultima.One.Domain.Out.Dungeons;

namespace WorldDomination.Ultima.One.Domain.Out.Interiors;

internal sealed partial class InteriorVisit
{
    internal const byte Throne = 0x3e;
    private const byte WestLock = 0x3c, EastLock = 0x3d;
    private const int Guard = 0x11, Jester = 0x13, King = 0x14, Merchant = 0x15, Princess = 0x16, Courtier = 0x32;
    private byte _keyFit;
    private bool _hasKey;
    private int _storeroom;

    private const int HitSound = 2, StepSound = 4, GuardSound = 7;
    private bool _stepped;

    internal bool Alerted { get; private set; }

    internal void RollKeyFit(DungeonRandom random) => _keyFit = (random.Next(1, 255) & 1) == 0 ? WestLock : EastLock;

    internal string Unlock()
    {
        if (Position.Y == 0 || CounterTile is not (WestLock or EastLock))
        {
            return "Nothing here.";
        }

        if (!_hasKey)
        {
            return "Thou hast not a key!";
        }

        if (CounterTile != _keyFit)
        {
            return "Thou hast not the correct key!";
        }

        int door = Offset(Position.X, Position.Y - 1);
        _layout[door] = Floor;
        _background[door] = Floor;
        return "The door is open!";
    }

    internal string GrantStoreroomAllowance()
    {
        _storeroom = 9;
        return "White gem. Take nine items from the storeroom.";
    }

    internal string Get(
        OutRecord record,
        DungeonRandom random,
        OutItemNames names)
    {
        byte tile = CounterTile;
        if (tile is not (0x37 or 0x39 or 0x3b))
        {
            return "No counter here.";
        }

        if (_storeroom == 0)
        {
            return "No storeroom allowance.";
        }

        _storeroom--;
        if (tile == 0x39)
        {
            int food = random.Next(2, 31);
            record.AddPurchasedFood(food);
            return FormattableString.Invariant($"Received {food} food.");
        }

        var kind = tile == 0x37 ? OutItemKind.Armour : OutItemKind.Weapon;
        int item = random.Next(1, OutInventory.Count(kind) - 1);
        if (record.Inventory.Owned(kind, item) < 255)
        {
            record.Inventory.ChangeOwned(kind, item, 1);
        }

        return $"Received {names.Get(kind, item)}.";
    }

    // 249d deliberately tests west twice and never tests northeast.
    internal bool PrincessAdjacent() =>
        IsPrincess(-1, 1) || IsPrincess(-1, 0) || IsPrincess(-1, -1) ||
        IsPrincess(0, 1) || IsPrincess(0, -1) || IsPrincess(-1, 0) ||
        IsPrincess(1, 1) || IsPrincess(1, 0);

    private bool IsPrincess(int dx, int dy) => ActorAt(Position.X + dx, Position.Y + dy) == Princess;

    internal OutAttackResult Attack(
        OutDirection direction,
        int range,
        int damage,
        OutRecord record,
        DungeonRandom random,
        List<string> messages)
    {
        var (dx, dy) = OutSession.DirectionDelta(direction);
        for (int distance = 1; distance <= range; distance++)
        {
            int x = Position.X + distance * dx;
            int y = Position.Y + distance * dy;
            int tile = CellAt(x, y);
            if (distance == range || tile is not (EmptyActor or HiddenTile))
            {
                int slot = Array.FindIndex(_actors, actor => actor.X == x && actor.Y == y);
                return slot < 0 || _actors[slot].Tile == EmptyActor
                    ? OutAttackResult.NoTarget
                    : Hit(
                        slot,
                        damage,
                        record,
                        random,
                        messages);
            }
        }

        return OutAttackResult.NoTarget;
    }

    private OutAttackResult Hit(
        int slot,
        int damage,
        OutRecord record,
        DungeonRandom random,
        List<string> messages)
    {
        var actor = _actors[slot];
        if (random.Next(1, 100) > unchecked((short)(record.Agility + 50)))
        {
            return OutAttackResult.Missed;
        }

        // 2b6d dispatches the named town/castle actors before applying damage.
        if (actor.Tile is not (Guard or Jester or King or Merchant or Princess or Courtier))
        {
            return OutAttackResult.NoTarget;
        }

        Alerted = true;
        if (damage < actor.Hits)
        {
            if (actor.Tile != King || CastleQuest != 1)
            {
                _actors[slot].Hits -= damage;
            }

            return OutAttackResult.Hit;
        }

        _background[Offset(actor.X, actor.Y)] = Floor;
        _actors[slot] = (EmptyActor, 127, actor.Y, actor.Hits);
        record.Earn(0, actor.Tile switch { Guard => 15, Princess => 0, _ => 1 });
        if (actor.Tile == Jester && Zone == OutZone.Castle)
        {
            // 2b6d: only a castle jester (zone 2) carries the key; a town bard does not.
            _hasKey = true;
            messages.Add("Thou hast found a key!");
        }

        return OutAttackResult.Killed;
    }

    // 2a73 runs for towns (zone 1) and castles (zone 2) alike. Every NPC step plays sound 4.
    internal void Act(
        OutRecord record,
        DungeonRandom random,
        List<string> messages,
        Action<int> play)
    {
        // 2a73: guards that did not move may attack after all NPC moves finish.
        Span<int> waiting = stackalloc int[ActorCount];
        int guards = 0;
        for (int i = 0; i < _actors.Length; i++)
        {
            _stepped = false;
            switch (_actors[i].Tile)
            {
                case Jester when !Alerted:
                    ActJester(
                        i,
                        record,
                        random,
                        messages);
                    break;
                case Courtier or Princess when !Alerted:
                    Wander(i, random);
                    break;
                case Princess:
                    _ = Approach(i, random.Next(1, 100) < 50);
                    break;
                case Guard when Alerted:
                    if (!MoveGuard(i))
                    {
                        waiting[guards++] = i;
                    }

                    break;
            }

            if (_stepped)
            {
                play(StepSound);
            }
        }

        foreach (int guard in waiting[..guards])
        {
            if (GuardAttack(
                guard,
                record,
                random,
                messages,
                play))
            {
                return;
            }
        }
    }

    private bool MoveGuard(int i)
    {
        int dx = Math.Abs(_actors[i].X - Position.X);
        int dy = Math.Abs(_actors[i].Y - Position.Y);
        return (dx >= 2 || dy >= 2) && dx + dy < 13 && Approach(i, verticalFirst: false);
    }

    private bool GuardAttack(
        int i,
        OutRecord record,
        DungeonRandom random,
        List<string> messages,
        Action<int> play)
    {
        if (Math.Abs(_actors[i].X - Position.X) < 2 && Math.Abs(_actors[i].Y - Position.Y) < 2)
        {
            // 294e: DS:4c5 and sound 7, then "Missed!" (DS:1e1) or "Hit!..." (DS:4d8), the damage
            // one character wide (a966) and " damage!" (DS:1d8) with sound 2.
            messages.Add("Attacked by guard!");
            play(GuardSound);
            if (random.Next(1, 255) < record.Stamina / 2 + record.Armour * 8 + 56)
            {
                messages.Add("Missed!");
            }
            else
            {
                int damage = random.Next(2, record.HitPoints / 128 + 15);
                messages.Add(FormattableString.Invariant($"Hit!...{damage} damage!"));
                play(HitSound);
                record.AddHitPoints(-damage);
            }
        }

        return record.HitPoints < 1;
    }

    private void ActJester(
        int i,
        OutRecord record,
        DungeonRandom random,
        List<string> messages)
    {
        bool town = Zone == OutZone.Town;
        if (Wander(i, random) == Player)
        {
            int weapon = OutInventory.Count(OutItemKind.Weapon) - 1;
            for (; weapon > 0; weapon--)
            {
                if (weapon != record.Weapon && record.Inventory.Owned(OutItemKind.Weapon, weapon) != 0)
                {
                    record.Inventory.ChangeOwned(OutItemKind.Weapon, weapon, -1);
                    break;
                }
            }

            bool noticed = random.Next(1, 255) < record.Agility + 128;
            if (weapon > 0)
            {
                if (noticed)
                {
                    // 252c: DS:443 in a town, DS:459 (with its leading space) in a castle.
                    messages.Add(town ? "Iolo stole something!" : " The jester stole something!");
                }

                return;
            }
        }

        if (random.Next(1, 255) < 15)
        {
            // 252c: DS:476/48b in a town, DS:49b/4b3 in a castle.
            messages.AddRange(town
                ? ["Iolo the Bard sings:", "Ho eyoh he hum!"]
                : ["Gwino the jester sings:", "I've got the key!"]);
        }
    }

    private int Wander(int i, DungeonRandom random)
    {
        int x = _actors[i].X + WanderDelta(random);
        int y = _actors[i].Y + WanderDelta(random);
        int tile = CellAt(x, y);
        if (tile == EmptyActor)
        {
            MoveActor(
                i,
                x,
                y);
        }

        return tile;
    }

    private static int WanderDelta(DungeonRandom random)
    {
        int delta = random.Next(1, 215) % 3;
        return delta == 2 ? -1 : delta;
    }

    private bool Approach(int i, bool verticalFirst)
    {
        int dx = Math.Sign(Position.X - _actors[i].X);
        int dy = Math.Sign(Position.Y - _actors[i].Y);
        return verticalFirst
            ? TryStep(i, 0, dy) || TryStep(i, dx, 0)
            : TryStep(i, dx, 0) || TryStep(i, 0, dy);
    }

    private bool TryStep(int i, int dx, int dy)
    {
        int x = _actors[i].X + dx;
        int y = _actors[i].Y + dy;
        if ((dx == 0 && dy == 0) || !Contains(x, y) || CellAt(x, y) is not (EmptyActor or HiddenTile))
        {
            return false;
        }

        MoveActor(
            i,
            x,
            y);
        return true;
    }

    private int CellAt(int x, int y)
    {
        if (!Contains(x, y))
        {
            return HiddenTile;
        }

        int actor = (x, y) == Position ? Player : ActorAt(x, y);
        if (actor != EmptyActor)
        {
            return actor;
        }

        byte tile = _layout[Offset(x, y)];
        return tile == HiddenTile ? HiddenTile : tile is Floor or >= TownTileSet.Count ? EmptyActor : 0;
    }

    private void MoveActor(int i, int x, int y)
    {
        _stepped = true;
        _background[Offset(_actors[i].X, _actors[i].Y)] = Floor;
        _actors[i].X = x;
        _actors[i].Y = y;
    }
}
