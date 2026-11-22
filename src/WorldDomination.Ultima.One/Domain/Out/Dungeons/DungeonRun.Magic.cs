namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed partial class DungeonRun
{
    private const int Prayer = 0, OpenSpell = 1, UnlockSpell = 2, Missile = 3, Steal = 4;
    private const int LadderDown = 5, LadderUp = 6, Blink = 7, Create = 8, Destroy = 9, Kill = 10;
    private const int ThiefClass = 3, CoffinAmbush = 104, TrapRoll = 75, MissileRange = 5;

    private static bool OpenOrLadder(DungeonCell cell) =>
        cell is DungeonCell.Open or DungeonCell.LadderUp or DungeonCell.LadderDown;

    internal DungeonCommandResult Open(OutRecord record, List<string> messages)
    {
        if (Grid.ItemAt(Position) != DungeonLevel.Coffin)
        {
            return DungeonCommandResult.NothingToOpen;
        }

        var ahead = Ahead();
        if (_random.Next(1, 255) < CoffinAmbush
            && Grid.MonsterAt(ahead) == DungeonLevel.Empty
            && Grid.TerrainAt(ahead) is not (DungeonCell.Wall or DungeonCell.SecretDoor))
        {
            // 59d7 can select the ambush branch on a door or field, where 58f8 does nothing.
            if (!OpenOrLadder(Grid.TerrainAt(ahead)))
            {
                return DungeonCommandResult.NothingToOpen;
            }

            Populate(
                Grid,
                ahead,
                bounded: true);
            messages.Add($"A {_data.MonsterName(Grid.MonsterAt(ahead))} appeared.");
            return DungeonCommandResult.Ambushed;
        }

        return Loot(record, messages);
    }

    internal DungeonCommandResult Unlock(OutRecord record, List<string> messages)
    {
        int roll = _random.Next(1, TrapRoll);
        if (Grid.ItemAt(Position) != DungeonLevel.Chest)
        {
            return DungeonCommandResult.NothingToOpen;
        }

        if (record.Agility < roll && record.Class != ThiefClass)
        {
            record.SetVitals(record.HitPoints - Level, record.Food);
            return DungeonCommandResult.Trapped;
        }

        return Loot(record, messages);
    }

    private DungeonCommandResult Loot(OutRecord record, List<string> messages)
    {
        Grid.SetItem(Position, 0);
        AwardCoins(record, _random.Next(3, Level * Level + 9), messages);
        return DungeonCommandResult.Looted;
    }

    internal DungeonCommandResult Cast(OutRecord record, List<string> messages)
    {
        int spell = record.Inventory.Readied(OutItemKind.Spell);
        if (spell is < Prayer or > Kill)
        {
            return DungeonCommandResult.SpellFailed;
        }

        if (spell == Prayer)
        {
            spell = _random.Next(1, Kill);
            spell = spell == Steal ? LadderDown : spell;
        }
        else if (record.Inventory.Owned(OutItemKind.Spell, spell) == 0)
        {
            return DungeonCommandResult.NoSpell;
        }
        else
        {
            record.Inventory.ChangeOwned(
                OutItemKind.Spell,
                spell,
                -1);
        }

        return ApplySpell(
            record,
            messages,
            spell);
    }

    private DungeonCommandResult ApplySpell(
        OutRecord record,
        List<string> messages,
        int spell)
    {
        var ahead = Ahead();
        switch (spell)
        {
            case OpenSpell when Grid.ItemAt(Position) == DungeonLevel.Coffin:
            case UnlockSpell when Grid.ItemAt(Position) == DungeonLevel.Chest:
                return Loot(record, messages);
            case Missile:
                return MagicMissile(record, messages);
            case LadderDown when Level < DungeonLevel.Bottom:
            case LadderUp:
                return MakeLadder(spell == LadderUp);
            case Blink:
                return Teleport();
            case Create when Grid.TerrainAt(ahead) == DungeonCell.Open
                && Grid.MonsterAt(ahead) == DungeonLevel.Empty && Grid.ItemAt(ahead) == 0:
                Grid[ahead.X, ahead.Y] = DungeonCell.Field;
                return DungeonCommandResult.FieldCreated;
            case Destroy when Grid.TerrainAt(ahead) == DungeonCell.Field:
                Grid[ahead.X, ahead.Y] = DungeonCell.Open;
                return DungeonCommandResult.FieldDestroyed;
            case Kill when Grid.MonsterAt(ahead) != DungeonLevel.Empty:
                return Hit(
                    record,
                    ahead,
                    101,
                    10000,
                    messages);
            case Steal:
                // 13a8 has no Steal effect and falls through to the success sound.
                return DungeonCommandResult.NoSpellEffect;
            default:
                return DungeonCommandResult.SpellFailed;
        }
    }

    private DungeonCommandResult MagicMissile(OutRecord record, List<string> messages)
    {
        if (FindTarget(MissileRange) is not { } target)
        {
            return DungeonCommandResult.SpellFailed;
        }

        if (!_random.TryDamage(
            1,
            record.Intelligence,
            out int damage))
        {
            return DungeonCommandResult.StalledRoll;
        }

        damage = record.Weapon switch
        {
            8 => damage * 3 / 2,
            9 => damage * 2,
            10 or 11 => damage * 3,
            _ => damage
        };
        return Hit(
            record,
            target,
            101,
            damage,
            messages);
    }

    private DungeonCommandResult MakeLadder(bool up)
    {
        var (x, y) = Position;
        if (Current == DungeonCell.Field || ((x | y) & 1) == 0)
        {
            return DungeonCommandResult.SpellFailed;
        }

        Grid[x, y] = up ? DungeonCell.LadderUp : DungeonCell.LadderDown;
        return DungeonCommandResult.LadderCreated;
    }

    private DungeonCommandResult Teleport()
    {
        (int X, int Y) target;
        do
        {
            target = (_random.Next(1, 9), _random.Next(1, 9));
        } while (target == Position || !Grid.IsFree(target));

        Position = target;
        return DungeonCommandResult.Teleported;
    }
}
