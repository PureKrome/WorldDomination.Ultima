using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Domain.Out;

// Commands and tiles are kept in OUT order; the two RNG streams are independent.
internal sealed class OutSurvival(
    OutRecord record,
    OutMap map,
    OutTileSet tiles,
    OutExecutable executable,
    DateTimeOffset time,
    Func<byte[]?>? shownTiles = null)
{
    // a5b4 draws into the 19 × 9 view; 0x32 is the projectile tile of 0fef and 81fc, 0x31 the spell's (18fc).
    internal const int Columns = 19, Rows = 9, CenterColumn = 9, CenterRow = 4, ArrowTile = 0x32, SpellTile = 0x31;
    private const int StepTicks = 2; // ac2b(2) between the later projectile steps.
    // INT 1Ch ticks at the PIT rate over the 16-bit divisor (as in OutSession's host clock).
    private const double TicksPerSecond = 1_193_182.0 / 65_536;
    private readonly List<OutAnimationFrame> _frames = [];
    private byte[]? _screen;
    private OutLineWriter? _writer;
    private OutStatus _shown;

    internal const int FirstMonster = 19, LastMonster = 47;
    private const int ExperiencePerLevel = 1000, SpawnLimit = 10;
    private const int SpawnChance = 0x16cc, StrengthTable = 0x3698, DamageTable = 0x368c;
    private const int ChaseChance = 0x36e8, FoodCadence = 0x36f8, WeaponRange = 0x26de;
    private const int ClockSeedBias = 0x6f1, HitSound = 2, AttackSound = 3, SwingSound = 7, FireSound = 8,
        FireBaseDamage = 30, FireRange = 3, FireChance = 80, SpellChance = 101, SpellSound = 5;
    private readonly DungeonRandom _random = new(
        unchecked((ushort)(record.Seed + (DungeonRandom.ContentsSeed(time) - ClockSeedBias) % 999)));

    internal DungeonRandom Random => _random;
    private int _axisState = executable.Word(0x17a4, 0);
    private int _monsterCount = record.Objects.Count(item => item.Tile >= FirstMonster);
    private int _foodCounter = 1;

    internal static bool HasSupportedTables(OutExecutable executable)
    {
        // 0cf3 targets tile IDs >= 19, including the unscheduled frame 48.
        for (int tile = FirstMonster; tile < OutTileSet.Count; tile++)
        {
            if (executable.Word(DamageTable, (tile - FirstMonster) / 2) == 0)
            {
                return false; // A zero-width random_range would never return in DOS.
            }

            if (tile <= LastMonster && executable.MonsterName(tile) is null)
            {
                return false; // 81fc prints the attacker's name from DS:2ab8; only tiles 19–47 act.
            }
        }

        return true;
    }

    internal byte TileAt((int X, int Y) point, int firstObject)
    {
        int index = record.FindObject(point, firstObject);
        return index >= 0 ? record.Objects[index].Tile : map.TileAt(point);
    }

    // af57–b08f animates displayed tiles only. The underlying actor/terrain IDs stay unchanged.
    internal byte AnimateTile(byte tile, int poll) => tile switch
    {
        4 when poll % 3 == 0 => (byte)(tile + (poll % 6 == 0 ? 0 : 1)),
        7 when poll % 4 != 0 => 8,
        14 or 25 => (byte)(tile + (poll & 1)),
        >= FirstMonster and <= LastMonster => (byte)(tile + (_random.Next(1, 100) & 1)),
        _ => tile
    };

    internal void CheckSpawn()
    {
        if (_monsterCount > SpawnLimit)
        {
            return;
        }

        int roll = _random.Next(1, 255);
        int rank = record.Experience / ExperiencePerLevel;
        if (roll >= executable.SignedWord(SpawnChance + rank * 2))
        {
            return;
        }

        _ = _random.Next(1, 8); // 7f4b: the capped value has no subsequent reader.
        int type = _random.Next(0, 149) / 10;
        byte terrain = type < 4 ? OutMap.Water : type < 9 ? OutMap.Woods : OutMap.Grass;
        int hits = 10 * executable.Word(StrengthTable, type) + rank + 2;
        var point = SpawnPoint(terrain);
        if (SpawnEdge(point) && TileAt(point, firstObject: 1) == terrain)
        {
            var monster = new OutObject(
                (byte)(FirstMonster + 2 * type),
                point,
                unchecked((short)hits));
            record.AddObject(monster, terrain);
            // 8099 increments even when b502 cannot append.
            _monsterCount++;
        }
    }

    private (int X, int Y) SpawnPoint(byte terrain)
    {
        var (x, y) = record.Position;
        while (true)
        {
            int dx = _random.Next(10, 15);
            int dy = _random.Next(5, 15);
            if ((_random.Next(1, 16) & 1) != 0)
            {
                dx = -dx;
            }

            if ((_random.Next(1, 16) & 1) != 0)
            {
                dy = -dy;
            }

            var point = OutMap.Wrap(x + dx, y + dy);
            // 8060 checks an initialized retry counter but this loop never increments it.
            if (SpawnEdge(point) || TileAt(point, firstObject: 1) == terrain)
            {
                return point;
            }
        }
    }

    private static bool SpawnEdge((int X, int Y) point) =>
        (point.X >= 84 ? point.X - 84 : point.X) is > 8 and < 159
        && (point.Y >= 78 ? point.Y - 78 : point.Y) is > 5 and < 150;

    internal void ConsumeFood()
    {
        if (_foodCounter >= executable.Word(FoodCadence, (int)record.Vehicle))
        {
            _foodCounter = 0;
            record.SetVitals(record.HitPoints, record.Food - 1);
        }

        _foodCounter++;
    }

    internal void Despawn(int continent)
    {
        for (int i = 1; i < record.Objects.Count; i++)
        {
            var item = record.Objects[i];
            if (item.Tile >= FirstMonster && OutMap.Continent(item.Position) == continent)
            {
                record.RemoveObjectAt(item.Position);
                _monsterCount--;
                i--;
            }
        }
    }

    // The a5b4 draws of one scene (a player attack, or the monsters' attacks after c3ca redraws the view).
    // The scene starts from the tiles DOS shows: the last poll's animated tiles, or a fresh view.
    private void BeginScene(byte[]? shown)
    {
        if (shown is { Length: Columns * Rows })
        {
            _screen = [.. shown];
            _shown = Current;
            return;
        }

        _screen = new byte[Columns * Rows];
        _shown = Current;
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                var point = OutMap.Wrap(
                    record.Position.X + column - CenterColumn,
                    record.Position.Y + row - CenterRow);
                _screen[row * Columns + column] = TileAt(point, firstObject: 0);
            }
        }
    }

    // a5b4(tile, column, row): the cell changes at once; Hold keeps it on screen while DOS waits.
    private void Draw(int column, int row, byte tile)
    {
        if (_screen is not null && (uint)column < Columns && (uint)row < Rows)
        {
            _screen[row * Columns + column] = tile;
        }
    }

    private void Hold(int ticks)
    {
        if (_screen is not null && ticks > 0)
        {
            _frames.Add(new([.. _screen], ticks, [.. _writer!.Lines], _writer.Open.Text, _shown));
        }
    }

    // play_sound blocks for the length of its routine (a speaker loop), and does nothing with sound off.
    private int SoundTicks(int id) => record.SoundEnabled
        ? (int)Math.Ceiling(OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds * TicksPerSecond)
        : 0;

    // The projectile of 0cf3 and 81fc at one step: tile on screen while the sound plays (step 1) or ac2b(2) waits.
    private void DrawStep(int step, int sound, int column, int row, byte projectile, byte restore)
    {
        Draw(column, row, projectile);
        Hold(step == 1 ? SoundTicks(sound) : StepTicks);
        Draw(column, row, restore);
    }

    /// <summary>Takes the stills drawn since the last call, in order.</summary>
    internal IReadOnlyList<OutAnimationFrame> TakeFrames()
    {
        OutAnimationFrame[] frames = [.. _frames];
        _frames.Clear();
        _screen = null;
        return frames;
    }

    private static int Reach(byte tile, (int X, int Y) delta)
    {
        int limit = tile is 23 or 25 or 31 or 47 ? 3 : 1;
        return Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) <= limit ? limit : 0;
    }

    private OutStatus Current => new(record.HitPoints, record.Food, record.Experience, record.Coins);

    internal void Act(int waterPhase, OutLineWriter writer, Action<int> play)
    {
        _writer = writer;
        Span<int> queue = stackalloc int[OutRecord.ObjectCapacity];
        int count = 0;
        for (int index = 1; index < record.Objects.Count; index++)
        {
            var item = record.Objects[index];
            if (item.Tile is < FirstMonster or > LastMonster)
            {
                continue;
            }

            var delta = (record.Position.X - item.Position.X, record.Position.Y - item.Position.Y);
            if (Reach(item.Tile, delta) != 0)
            {
                queue[count++] = index;
            }
            else
            {
                Chase(index, item);
            }
        }

        if (count > 0)
        {
            BeginScene(null); // c3ca redraws the view after the monsters have moved.
        }

        while (count > 0 && record.HitPoints > 0)
        {
            var attacker = record.Objects[queue[--count]];
            AttackPlayer(
                attacker.Tile,
                attacker.Position,
                waterPhase,
                play);
        }
    }

    private void Chase(int index, OutObject item)
    {
        var (x, y) = item.Position;
        var horizontal = OutMap.Wrap(x + Math.Sign(record.Position.X - x), y);
        var vertical = OutMap.Wrap(x, y + Math.Sign(record.Position.Y - y));
        _axisState = (_axisState * 0xe5d + 3) & 0x7fff; // 91d4 returns a raw word, not random_range(1,10).
        if ((_axisState & 1) != 0)
        {
            _ = TryStep(index, item, vertical) || TryStep(index, item, horizontal);
        }
        else
        {
            _ = TryStep(index, item, horizontal) || TryStep(index, item, vertical);
        }
    }

    private bool TryStep(int index, OutObject item, (int X, int Y) point)
    {
        if (point == item.Position || _random.Next(1, 100) > executable.Word(ChaseChance, (int)record.Vehicle))
        {
            return false;
        }

        byte tile = TileAt(point, firstObject: 0);
        bool canMove = item.Tile switch
        {
            <= 25 => tile == OutMap.Water && SpawnEdge(point),
            31 or 35 => tile == OutMap.Woods && SpawnEdge(point),
            _ => tile is >= 4 and <= 9 || tile is OutMap.Grass or OutMap.Woods && SpawnEdge(point)
        };
        if (canMove)
        {
            record.MoveObject(
                index,
                point,
                map.TileAt(point));
        }

        return canMove;
    }

    private void AttackPlayer(
        byte tile,
        (int X, int Y) source,
        int waterPhase,
        Action<int> play)
    {
        // 81fc prints "<name> attacks!" inline (a043), then plays sound 3 on the first projectile step; the open
        // row shows that text during every frame of the ray.
        string name = executable.MonsterName(tile) ?? ""; // HasSupportedTables rejects missing names.
        _writer!.Print(name);
        _writer.Print(OutText.Attacks);
        play(AttackSound);
        var delta = (X: record.Position.X - source.X, Y: record.Position.Y - source.Y);
        int range = Reach(tile, delta);
        for (int step = 1; step <= range; step++)
        {
            source = (source.X + Math.Sign(delta.X), source.Y + Math.Sign(delta.Y));
            // 81fc draws tile 0x32 at the step, then redraws the tile_at(…, 0) it covered.
            byte restore = ProjectileTile(
                source,
                record.FindObject(source, first: 0),
                waterPhase);
            DrawStep(
                step,
                AttackSound,
                CenterColumn + source.X - record.Position.X,
                CenterRow + source.Y - record.Position.Y,
                ArrowTile,
                restore);
            if (source == record.Position || restore == OutMap.Mountains)
            {
                break;
            }
        }

        int roll = _random.Next(1, 255); // 8320: even a ray that never reaches the player draws this.
        if (source == record.Position && roll < 200 - record.Stamina / 2 - 8 * record.Armour)
        {
            Draw(CenterColumn, CenterRow, ArrowTile); // 81fc: the projectile lands on the player for the length of sound 2.
            int damage = _random.Next(1, 2 * DamageFactor(tile) + 1);
            play(HitSound);
            Hold(SoundTicks(HitSound)); // The text follows the sound: the frame still shows the open attack line.

            // Short names end the line with " Hit!" (DS:16ea); longer names put "Hit! " (DS:1ac) on the
            // damage line. a966 prints the damage two characters wide before " damage" (DS:20c).
            if (name.Length < 11)
            {
                _writer.Line(OutText.HitBang);
            }
            else
            {
                _writer.Line("");
                _writer.Print(OutText.HitPrefix);
            }

            _writer.Print(damage.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(2));
            _writer.Line(OutText.DamageWord);
            Draw(CenterColumn, CenterRow, record.Objects[0].Tile);
            record.SetVitals(record.HitPoints - damage, record.Food);
            _shown = _shown with { HitPoints = record.HitPoints }; // bc8f redraws the hit points (and ends the print at column 1).
            _writer.ResetCursor();
        }
        else
        {
            // A blocked ray and a failed roll both print "Missed!" (DS:1e1), after a space for short names.
            Draw(CenterColumn, CenterRow, record.Objects[0].Tile);
            if (name.Length < 9)
            {
                _writer.Print(" ");
            }
            else
            {
                _writer.Line("");
            }

            _writer.Line(OutText.Missed);
        }
    }

    internal int ReadiedWeaponRange() =>
        record.Weapon is >= 0 and <= 15 && executable.Word(WeaponRange, record.Weapon) is >= 1 and <= 3 and var range
            ? range : 0;

    internal int? RollWeaponDamage()
    {
        int maximumDamage = unchecked((ushort)(record.Strength + 8 * record.Weapon));
        return maximumDamage > 2 ? _random.Next(2, maximumDamage) : null;
    }

    // 0fef non-weapon branch (cmd_fire): damage 30 + random(1, vehicle * 10), range 3, hit chance 80.
    internal int RollVehicleDamage() => FireBaseDamage + _random.Next(1, (int)record.Vehicle * 10);

    internal OutAttackResult AttackMonster(OutDirection direction, int waterPhase, OutLineWriter writer, Action<int> play)
    {
        if (RollWeaponDamage() is not { } damage)
        {
            return OutAttackResult.Unavailable;
        }

        return Shoot(direction, waterPhase, writer, play, SwingSound, ReadiedWeaponRange(), damage, unchecked((short)(record.Agility + 50)), ArrowTile);
    }

    // 1072 with a vehicle: 0fef draws the damage after the direction, then 0cf3 runs with sound 8, range 3, chance 80.
    internal OutAttackResult FireVehicle(OutDirection direction, int waterPhase, OutLineWriter writer, Action<int> play) =>
        Shoot(direction, waterPhase, writer, play, FireSound, FireRange, RollVehicleDamage(), FireChance, ArrowTile);

    // 18fc: 0cf3(dir, 7, 3, damage, 101, 0x31). The hit roll is still drawn, but 101 can never be exceeded.
    internal OutAttackResult CastRay(OutDirection direction, int waterPhase, OutLineWriter writer, Action<int> play, int damage) =>
        Shoot(direction, waterPhase, writer, play, SwingSound, FireRange, damage, SpellChance, SpellTile);

    // 18fc after the roll: the incantation (DS:0360 or DS:0371) is still open on row 24 while sound 5 plays; only then
    // does ac0a(DS:019b) end the line and 0cf3 start the ray.
    internal void Incant(OutLineWriter writer, string incantation, Action<int> play)
    {
        _writer = writer;
        BeginScene(shownTiles?.Invoke());
        writer.Print(incantation);
        play(SpellSound);
        Hold(SoundTicks(SpellSound));
        writer.Line("");
    }

    // 1769: a 25% roll removes the first monster the 8194 reach allows. a5b4 flashes tile 0x31 over it, DS:033b is
    // printed, sound 5 plays, then map_tile_at redraws the terrain and remove_object removes it.
    internal bool Banish(OutLineWriter writer, Action<int> play)
    {
        for (int index = 1; index < record.Objects.Count; index++)
        {
            var item = record.Objects[index];
            var delta = (record.Position.X - item.Position.X, record.Position.Y - item.Position.Y);
            if (item.Tile < FirstMonster || Reach(item.Tile, delta) == 0)
            {
                continue;
            }

            _writer = writer;
            BeginScene(shownTiles?.Invoke());
            int column = CenterColumn + item.Position.X - record.Position.X;
            int row = CenterRow + item.Position.Y - record.Position.Y;
            Draw(column, row, SpellTile);
            writer.Line(OutText.MonsterRemoved);
            play(SpellSound);
            Hold(SoundTicks(SpellSound));
            Draw(column, row, map.TileAt(item.Position));
            record.RemoveObjectAt(item.Position);
            return true;
        }

        return false;
    }

    // 0cf3 for the overworld: the sound argument plays on the first projectile step, hit or not.
    private OutAttackResult Shoot(
        OutDirection direction,
        int waterPhase,
        OutLineWriter writer,
        Action<int> play,
        int sound,
        int range,
        int damage,
        int chance,
        byte projectile)
    {
        _writer = writer;
        play(sound);
        BeginScene(shownTiles?.Invoke());
        int index = FindTarget(direction, waterPhase, range, sound, projectile);
        if (index < 0)
        {
            writer.Line(OutText.Miss); // 0cf3: DS:01f1 when the ray reaches no monster.
            return OutAttackResult.NoTarget;
        }

        var monster = record.Objects[index];
        string name = executable.MonsterName(monster.Tile) ?? "";
        if (_random.Next(1, 100) > chance)
        {
            writer.Print(OutText.MissedThe);
            writer.Print(name);
            writer.Line(OutText.Exclaim);
            return OutAttackResult.Missed;
        }

        // 0cf3 draws the projectile on the target again; it stays while sound 2 plays, then the monster
        // (a wound) or the terrain it stood on (a kill) is redrawn.
        int column = CenterColumn + monster.Position.X - record.Position.X;
        int row = CenterRow + monster.Position.Y - record.Position.Y;
        byte standing = monster.Tile;
        Draw(column, row, projectile);
        bool wounded = record.DamageObject(index, damage) > 0;
        writer.Print(wounded ? OutText.HitThe : OutText.KilledThe);
        writer.Print(name);
        if (wounded)
        {
            // DS:018f after a short name (under 7 characters) or DS:018d ending the line, and the damage two
            // characters wide before DS:020c. The text is printed before sound 2 holds the projectile.
            if (name.Length < 7)
            {
                writer.Print(OutText.ShortExclaim);
            }
            else
            {
                writer.Line(OutText.Exclaim);
            }

            writer.Print(damage.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(2));
            writer.Line(OutText.DamageWord);
            play(HitSound); // 0cf3: sound 2 on a wound and again on a kill.
            Hold(SoundTicks(HitSound));
            Draw(column, row, standing);
            return OutAttackResult.Hit;
        }

        // A kill: "Killed the <name>" stays open while sound 2 holds the projectile, then 0761 ends it.
        var target = record.Objects[index];
        record.RemoveObjectAt(target.Position);
        _monsterCount--;
        int factor = DamageFactor(target.Tile);
        int coins = _random.Next(1, 4 * factor) + 10;
        int experience = _random.Next(2, 5 * factor);
        int before = record.Coins;
        record.Earn(coins, experience);
        play(HitSound);
        Hold(SoundTicks(HitSound));
        Draw(column, row, map.TileAt(target.Position)); // 0cf3: map_tile_at once the monster is gone.

        // 0761 with the name length: DS:018f or DS:018d, then the coin breakdown; nothing when the gain is capped to 0.
        int gain = record.Coins - before;
        writer.Coins(gain, name.Length);
        if (gain != 0)
        {
            _shown = _shown with { Coins = record.Coins }; // bdb0.
        }

        _shown = _shown with { Experience = record.Experience }; // bd65.
        writer.ResetCursor(); // bd65 ends with 9fd6(1,0x18).
        return OutAttackResult.Killed;
    }
    private int FindTarget(OutDirection direction, int waterPhase, int range, int sound, byte projectile)
    {
        var (dx, dy) = OutSession.DirectionDelta(direction);
        for (int step = 1; step <= range; step++)
        {
            var point = (record.Position.X + step * dx, record.Position.Y + step * dy);
            int index = record.FindObject(point, first: 1);
            byte tile = ProjectileTile(
                point,
                index,
                waterPhase);
            DrawStep(step, sound, CenterColumn + step * dx, CenterRow + step * dy, projectile, tile);
            if (tile >= FirstMonster)
            {
                return index;
            }

            if (tile == OutMap.Mountains)
            {
                break;
            }
        }

        return -1;
    }

    private byte ProjectileTile((int X, int Y) point, int index, int waterPhase) =>
        index >= 0 ? record.Objects[index].Tile : map.ProjectileTerrain(
            point,
            record,
            tiles,
            waterPhase);

    private int DamageFactor(byte tile) => executable.Word(DamageTable, (tile - FirstMonster) / 2);

    internal void BeginDeath() => record.BeginDeath();

    internal void ClearMonsters()
    {
        for (int continent = 0; continent < 4; continent++)
        {
            Despawn(continent);
        }
    }

    internal bool Resurrect()
    {
        var (x, y) = record.Position;
        int region = OutMap.Continent(record.Position);
        if (!HasResurrectionTile(x, y, region))
        {
            return false;
        }

        record.RestoreEquipment();
        while (true)
        {
            var point = ResurrectionPoint(
                x,
                y,
                _random.Next(3, 23) - 13,
                _random.Next(3, 23) - 13);
            if (OutMap.Continent(point) == region && TileAt(point, firstObject: 1) is OutMap.Grass or OutMap.Woods)
            {
                record.PlaceOnFoot(point, TileAt(point, firstObject: 1));
                return true;
            }
        }
    }

    private bool HasResurrectionTile(int x, int y, int region)
    {
        for (int dx = -10; dx <= 10; dx++)
        {
            for (int dy = -10; dy <= 10; dy++)
            {
                var point = ResurrectionPoint(
                    x,
                    y,
                    dx,
                    dy);
                if (OutMap.Continent(point) == region && TileAt(point, firstObject: 1) is OutMap.Grass or OutMap.Woods)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static (int X, int Y) ResurrectionPoint(int x, int y, int dx, int dy) =>
        (x + dx is >= 2 and <= 165 ? x + dx : x, y + dy is >= 2 and <= 153 ? y + dy : y);
}
