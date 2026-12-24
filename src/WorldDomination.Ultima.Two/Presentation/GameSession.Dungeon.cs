using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Presentation.Dungeon;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>The command loop and the turn of a tower or dungeon (<c>27c0-29c4</c>, <c>115e-12d8</c>). Evidence: docs/exe/ULTIMAII-dungeon-engine.md.</summary>
public sealed partial class GameSession
{
    private const string MonsterSpritesFile = "MONSTERS";
    private const byte DescendKey = (byte)'D';
    private const byte GetKey = (byte)'G';
    private const byte IgniteKey = (byte)'I';
    private const byte KlimbKey = (byte)'K';
    private const byte XitKey = (byte)'X';

    private readonly DungeonRenderer _renderer = new();
    private byte[]? _monsterSprites;

    private bool InDungeon => _world!.MapNumber > LastTownMap;

    // 2833-285e: forward, left, right, back and space are the loop's own; every other key goes to dispatch_command at 09fb, which stores no [5d] and does not clear the torch [26].
    private void DispatchDungeon(OverworldState world, byte key)
    {
        switch (key)
        {
            case KeyReader.North:
                Move(world, DungeonMove.Forward(world, _random));
                break;
            case KeyReader.South:
                Move(world, DungeonMove.Back(world));
                break;
            case KeyReader.West:
                Move(world, DungeonMove.TurnLeft(world));
                break;
            case KeyReader.East:
                Move(world, DungeonMove.TurnRight(world));
                break;
            case SpaceBarKey:
                Move(world, DungeonMove.Pass(world));
                break;
            case < FirstLetter or > LastLetter:
                _window.Print("-ILLEGAL COMMAND!");
                Refuse();
                break;
            default:
                DungeonLetter(key)?.Invoke(world);
                break;
        }
    }

    // The handlers that differ on maps 4 and 5 (or exist only there); every other letter is the handler the world loop uses, which tests the map itself.
    private Action<OverworldState>? DungeonLetter(byte key) => key switch
    {
        AttackKey => AttackAhead,
        CastKey => CastInDungeon,
        GetKey => world => Finish(DungeonGet.Run(world, _random)),
        DescendKey => world => ChangeLevel(DungeonLevels.Descend(world)),
        KlimbKey => world => ChangeLevel(DungeonLevels.Klimb(world)),
        IgniteKey => world => Finish(IgniteCommand.Run(world)),
        XitKey => world => Finish(XitCommand.Run(world)),
        _ => Letter(key)
    };
    // 28a5-290f: a trap clears the view before its text (28b2); a trap that kills goes to player_dies with no turn.
    private void Move(OverworldState world, DungeonMoveResult result)
    {
        if (result.Outcome is DungeonMoveOutcome.TrapEscaped or DungeonMoveOutcome.Died)
        {
            _video.ClearPlayfield();
        }

        _window.Print(result.Text);
        if (result.Outcome == DungeonMoveOutcome.Died)
        {
            ShowDeath(world);
            return;
        }

        EndCommand();
    }

    // 2b9b to 2e16-2f61: the cell ahead, so no direction read, and no paralysis test. Sounds for later: 5fe0 (2e17), 5ed7 (2e99) between two flashes 523e.
    private void AttackAhead(OverworldState world)
    {
        _window.Print(AttackText);
        foreach (var e in DungeonAttack.Attack(world, _random).Events)
        {
            _window.Print(CombatTexts.DungeonAttack(e));
        }

        EndCommand();
    }

    // 310b-3309. A spell that works prints nothing of its own, but for a new level (382a) and a kill (2f02). Sounds for later: 5fc3 when a charge is taken (31b0) and
    // 5e83 after each of the three refusals (317f, 31aa, 323e).
    private void CastInDungeon(OverworldState world)
    {
        PrintCast(world);
        var result = DungeonSpells.Cast(world, _random, _bugs);
        if (result.Fault is { } fault)
        {
            ShowFault(fault);
            return;
        }

        _window.Print(result.Outcome switch
        {
            DungeonSpellOutcome.NeedWandOrStaff => NeedWandText,
            DungeonSpellOutcome.NoCharge => NoSpellText,
            DungeonSpellOutcome.Failed => SpellFailedText,
            DungeonSpellOutcome.LevelChanged => DungeonLevels.LevelText(world.DungeonLevel),
            DungeonSpellOutcome.MonsterKilled => CombatTexts.Killed(result.Killed!.Value),
            _ => string.Empty
        });
        EndCommand();
    }

    private void ChangeLevel(LevelChangeResult result)
    {
        _window.Print(result.Text);
        if (result.Fault is { } fault)
        {
            ShowFault(fault);
            return;
        }

        EndCommand();
    }

    // 115e-12d8: the monsters, the torch, the view, the food and the status panel. A dark turn clears the view (1299) before IT'S DARK!; the turn in which the torch
    // burns out prints its text and draws nothing, so that turn still shows the last view (12ae-12cd, 600d).
    private void EndDungeonTurn(OverworldState world)
    {
        var turn = DungeonTurn.Run(world, _random, _bugs);
        foreach (var e in turn.Events)
        {
            string? text = e.Kind switch
            {
                DungeonEventKind.TorchBlownOut => DungeonTurn.BlownOut,
                DungeonEventKind.FoodStolen => DungeonTurn.Gremlin,
                DungeonEventKind.StrongMagic => DungeonTurn.Magic,
                _ => null
            };
            if (text is not null)
            {
                _window.Print(text + "\n");
            }
        }

        if (turn.ReachedTorch)
        {
            if (turn.Light == DungeonLight.Dark)
            {
                _video.ClearPlayfield();
                _window.Print(DungeonTurn.Dark + "\n");
            }
            else if (turn.Light == DungeonLight.BurnedOut)
            {
                _window.Print(DungeonTurn.BurnedOut + "\n");
            }

            if (!DrawDungeon(world))
            {
                return;
            }
        }

        if (turn.Died)
        {
            ShowDeath(world);
            return;
        }

        _window.DrawStatus(world.ToPlayerRecord());
        StartCommandLine();
    }

    // 6000: only a lit torch draws. MONSTERS is read once from the player's game files (07f3-07fc: its first 0x800 bytes). False when it cannot be read.
    private bool DrawDungeon(OverworldState world)
    {
        if (!DungeonState.IsLit(world))
        {
            return true;
        }

        _monsterSprites ??= _store.ReadHead(MonsterSpritesFile, DungeonRenderer.MonstersSize);
        if (_monsterSprites is null)
        {
            ShowFault(new OverworldFault(OverworldFaultKind.FileUnreadable, MonsterSpritesFile));
            return false;
        }

        _renderer.Render(DungeonState.Cells(world), DungeonState.Viewpoint(world), lit: true, _monsterSprites, _video);
        return true;
    }
}
