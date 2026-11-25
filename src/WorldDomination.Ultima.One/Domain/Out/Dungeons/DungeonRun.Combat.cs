namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed partial class DungeonRun
{
    private const int InitialSpawns = 3, TypesPerFloor = 5;
    private const int HitSound = 2, AttackSound = 3, SpellHitSound = 5, SwingSound = 7;
    private const int SpawnFailures = 500, CoffinTypeAttempts = 50, ChaseLimit = 7;
    private const int Thief = 2, Cube = 9, Gremlin = 16, MindWhipper = 21;
    private int _exitBonus;

    internal event Action<int>? MonsterKilled;

    private void Spawn(DungeonLevel grid)
    {
        for (int failures = 0; failures <= SpawnFailures; failures++)
        {
            var cell = (X: _random.Next(0, 242) % 9 + 1, Y: _random.Next(0, 242) % 9 + 1);
            if (!grid.IsFree(cell) || grid.ItemAt(cell) == DungeonLevel.Chest)
            {
                continue;
            }

            // 46c4–46de: the last candidate and the player's cell abort, not retry.
            if (failures < SpawnFailures && cell != Position)
            {
                Populate(grid, cell, bounded: false);
            }

            return;
        }
    }

    private void Populate(
        DungeonLevel grid,
        (int X, int Y) cell,
        bool bounded)
    {
        int index, attempts = 0;
        do
        {
            index = _random.Next(0, 49) / 10;
        } while (_usedTypes[index] && (!bounded || ++attempts < CoffinTypeAttempts));

        _usedTypes[index] = true;
        int type = (Level - 1) / 2 * TypesPerFloor + index;
        grid.SetMonster(cell, type);
        grid.SetHits(cell, _random.Next(1, Level * Level + 1) + 10 + type);
    }

    internal void Act(OutRecord record, List<string> messages)
    {
        bool stepped = false;
        for (int x = 1; x < DungeonLevel.Border; x++)
        {
            for (int y = 1; y < DungeonLevel.Border; y++)
            {
                var source = (X: x, Y: y);
                if (Grid.MonsterAt(source) != DungeonLevel.Empty && Grid.ItemAt(source) < DungeonLevel.Moved - 1)
                {
                    int dx = Position.X - x, dy = Position.Y - y;
                    int distance = Math.Abs(dx) + Math.Abs(dy);
                    if (distance == 1)
                    {
                        MonsterAttack(
                            record,
                            source,
                            messages);
                    }
                    else if (distance < ChaseLimit)
                    {
                        stepped = Chase(
                            source,
                            (Math.Sign(dx), Math.Sign(dy)),
                            stepped);
                    }
                }

                // 8bbf/8bc6 break only the inner loop.
                if (record.HitPoints < 1 || record.Food < 1)
                {
                    break;
                }
            }
        }

        Grid.ClearMoves();
    }

    private bool Chase(
        (int X, int Y) source,
        (int X, int Y) delta,
        bool stepped)
    {
        // 8b97/8b9a: a purely vertical chaser inherits the preceding step result.
        if (delta.X != 0)
        {
            stepped = Step(source, (source.X + delta.X, source.Y));
        }

        return !stepped && delta.Y != 0 ? Step(source, (source.X, source.Y + delta.Y)) : stepped;
    }

    private bool Step((int X, int Y) source, (int X, int Y) target)
    {
        if (!Grid.IsFree(target))
        {
            return false;
        }

        // 8a9a–8aa6 copy type only. HP stays in its original cell.
        Grid.SetMonster(target, Grid.MonsterAt(source));
        Grid.SetMonster(source, DungeonLevel.Empty);
        Grid.SetItem(target, Grid.ItemAt(target) + DungeonLevel.Moved);
        return true;
    }

    private void MonsterAttack(
        OutRecord record,
        (int X, int Y) source,
        List<string> messages)
    {
        if (Current == DungeonCell.Field || (Grid.TerrainAt(source) == DungeonCell.Door && DungeonLevel.StopsSight(Current)))
        {
            return;
        }

        int type = Grid.MonsterAt(source);
        // 873d: "Attacked by <name>!" (DS:16f0, print_monster_name, DS:018d), then sound 3 before the hit roll.
        messages.Add(OutText.AttackedBy + DungeonData.PrintedName(type) + OutText.Exclaim);
        Sound(AttackSound);
        if (_random.Next(1, 255) <= record.Stamina / 2 + record.Armour * 8 + 56)
        {
            messages.Add(OutText.Missed);
            return;
        }

        int special = _random.Next(1, 255);
        int damage = Level + type * type;
        if (damage > 255)
        {
            damage = _random.Next(type + 1, 255);
        }

        if (type == Cube && record.Armour != 0)
        {
            record.Inventory.ChangeOwned(
                OutItemKind.Armour,
                record.Armour,
                -1);
            record.Inventory.SetReadied(OutItemKind.Armour, 0);
            messages.Add(OutText.ArmorDestroyed);
        }
        else if (type == Gremlin)
        {
            record.SetVitals(record.HitPoints, record.Food / 2);
            messages.Add(OutText.GremlinStole);
        }
        else if (type == MindWhipper && special < 128)
        {
            record.SetIntelligence(record.Intelligence / 2 + 5);
            messages.Add(OutText.MentalAttack);
        }
        else
        {
            if (type == Thief && StealWeapon(record) is > 0 and var stolen)
            {
                // 873d: "Thief stole a" then "n " before a vowel (b900) or a space; names over 11 characters
                // go on their own line.
                string name = DungeonData.WeaponName(stolen);
                string prefix = OutText.ThiefStole + (OutText.IsVowel(name) ? OutText.ArticleN : " ");
                messages.AddRange(name.Length > 11 ? [prefix, name] : [prefix + name]);
            }

            Sound(HitSound); // 873d: sound 2 with the damage, unless a special attack replaced it.
            record.SetVitals(record.HitPoints - damage, record.Food);
            messages.Add(OutText.HitPrefix + damage.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + OutText.DamageSuffix);
        }
    }

    private static int StealWeapon(OutRecord record)
    {
        for (int index = 1; index < OutInventory.Count(OutItemKind.Weapon); index++)
        {
            if (index != record.Weapon && record.Inventory.Owned(OutItemKind.Weapon, index) != 0)
            {
                record.Inventory.ChangeOwned(
                    OutItemKind.Weapon,
                    index,
                    -1);
                return index;
            }
        }

        return 0;
    }

    internal DungeonCommandResult Attack(
        OutRecord record,
        int range,
        List<string> messages)
    {
        if (range == 0)
        {
            return DungeonCommandResult.CannotAttack;
        }

        Sound(SwingSound); // 0c52 plays sound 7 before it looks for a target.
        if (FindTarget(range) is not { } target)
        {
            messages.Add(OutText.Nothing); // 0c52: DS:01e9 when the ray finds no cell to hit.
            return DungeonCommandResult.NoTarget;
        }

        return _random.TryDamage(
            2,
            record.Strength + record.Weapon * 8,
            out int damage)
            ? Hit(
                record,
                target,
                unchecked((short)(record.Agility + 50)),
                damage,
                HitSound,
                messages)
            : DungeonCommandResult.StalledRoll;
    }

    private (int X, int Y)? FindTarget(int range)
    {
        for (int distance = 1; distance <= range; distance++)
        {
            var cell = Ahead(distance);
            var terrain = Grid.TerrainAt(cell);
            if (DungeonLevel.BlocksMovement(terrain))
            {
                break;
            }

            if (Grid.MonsterAt(cell) != DungeonLevel.Empty)
            {
                return cell;
            }

            if (terrain == DungeonCell.Door)
            {
                break;
            }
        }

        return null;
    }

    private DungeonCommandResult Hit(
        OutRecord record,
        (int X, int Y) target,
        int chance,
        int damage,
        int sound,
        List<string> messages)
    {
        if (_random.Next(1, 100) > chance || DungeonLevel.BlocksMovement(Current)
            || (Current == DungeonCell.Door && !OpenOrLadder(Grid.TerrainAt(target))))
        {
            messages.Add(OutText.Missed); // 0953: DS:01e1 for a failed roll or a blocked cell.
            return DungeonCommandResult.Missed;
        }

        Sound(sound); // 0953 plays its sound argument (2 weapon, 5 spell) once the hit lands.

        int remaining = Grid.HitsAt(target) - damage;
        int type = Grid.MonsterAt(target);
        string name = DungeonData.PrintedName(type);
        const int Annihilate = 10000; // 0953: the Kill spell prints " destroyed!" (DS:01b2) and no "Hit! ".
        bool destroyed = damage == Annihilate;
        if (remaining > 0)
        {
            Grid.SetHits(target, remaining);
            messages.Add((destroyed ? "" : OutText.HitPrefix) + damage.ToString(System.Globalization.CultureInfo.InvariantCulture) + OutText.DamageSuffix);
            return DungeonCommandResult.Hit;
        }

        // 0aa7: campaign notification before coins, flag clearing, XP and replacement.
        MonsterKilled?.Invoke(type);
        messages.Add((destroyed ? "" : OutText.HitPrefix) + name + (destroyed ? OutText.Destroyed : OutText.Killed)); // 0a35/0a44: DS:01ac "Hit! " first unless the Kill spell.
        AwardCoins(record, _random.Next(2, Level * 3 + 10 + type), messages, resetCursor: true); // 0953 calls bd65 after 0761.
        _usedTypes[type % TypesPerFloor] = false;
        Grid.SetMonster(target, DungeonLevel.Empty);
        Grid.SetHits(target, 0);
        int experience = _random.Next(2, Level * Level + 10);
        record.Earn(0, experience);
        _exitBonus = unchecked((short)(_exitBonus + experience * 2));
        Spawn(Grid);
        return DungeonCommandResult.Killed;
    }

    internal void AwardExitBonus(OutRecord record, List<string> messages)
    {
        int before = record.HitPoints;
        record.SetVitals(unchecked((short)(before + _exitBonus)), record.Food);
        int gain = record.HitPoints - before;
        if (gain != 0)
        {
            // 56f7: DS:0b8d, the bonus one column wide, DS:0cbf, a line break above 999, then DS:0cc5.
            string amount = OutText.ThouDostGain + gain.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + OutText.HitSpace;
            if (gain > 999)
            {
                messages.AddRange([amount, OutText.Points]);
            }
            else
            {
                messages.Add(amount + OutText.Points);
            }
        }
    }

    private OutOpenRow _openRow;

    /// <summary>
    /// The unfinished row left by the last command: 0953 and 1351 print "Thou dost find: " (DS:01c7) before 0761, and
    /// 0761 prints nothing when the gain is capped to 0, so the prefix stays open. After a kill (0953) bd65 puts the cursor at
    /// column 1; 1351 has no redraw, so the cursor stays after the prefix. Taking it clears it.
    /// </summary>
    internal OutOpenRow TakeOpenRow()
    {
        var row = _openRow;
        _openRow = default;
        return row;
    }

    // 0761 caps the award at 9999 - coins; the caller has printed "Thou dost find: " (DS:01c7) inline.
    private void AwardCoins(
        OutRecord record,
        int coins,
        List<string> messages,
        bool resetCursor = false)
    {
        int before = record.Coins;
        record.Earn(coins, 0);
        var writer = new OutLineWriter(messages);
        writer.Print(OutText.ThouDostFind);
        writer.Coins(record.Coins - before, 0);
        if (resetCursor)
        {
            writer.ResetCursor(); // bd65 ends with 9fd6(1,0x18): the open prefix is overwritten from column 1.
        }

        _openRow = writer.Open;
    }
}
