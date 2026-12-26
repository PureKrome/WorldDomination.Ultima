using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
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
        if (result.Outcome is DungeonMoveOutcome.TrapEscaped or DungeonMoveOutcome.Died)
        {
            SoundTrap();
        }

        if (result.Outcome == DungeonMoveOutcome.Died)
        {
            ShowDeath(world);
            return;
        }

        End(result.End);
    }

    // A blocked step and a D)escend without a way down leave through 0a30, so they beep (2881, 2997, 336d).
    private void End(CommandEnd end)
    {
        if (end == CommandEnd.Beeped)
        {
            Refuse();
        }
        else
        {
            EndCommand();
        }
    }

    // 2b9b to 2e16-2f61: the cell ahead, so no direction read, and no paralysis test. The original draws the disc (2e96) over the view that still shows the monster, takes it away
    // (2e9c) and only then clears the monster (2ed1-2f00); the view is redrawn by the turn that follows. So the view as it is now is held for the length of the disc (U2-G12 part 5).
    private void AttackAhead(OverworldState world)
    {
        _window.Print(AttackText);
        HoldView();
        int cued = _pendingFlashes.Count;
        var events = DungeonAttack.Attack(world, _random).Events;
        SoundCombat(SpeakerSound.Sweep5fe0, SpeakerSound.Sweep5ed7, null, events);
        for (int i = cued; i < _pendingFlashes.Count; i++)
        {
            _pendingFlashes[i] = _pendingFlashes[i] with { HoldsView = _pendingFlashes[i].Flash.Shape == FlashShape.Disc };
        }

        foreach (var e in events)
        {
            _window.Print(CombatTexts.DungeonAttack(e));
        }

        EndCommand();
    }

    // 310b-3309. A spell that works prints nothing of its own, but for a new level (382a) and a kill (2f02). 5fc3 sounds when a charge is taken (31b0) and 5e83 after each of
    // the refusals (317f, 31aa, 323e).
    private void CastInDungeon(OverworldState world)
    {
        PrintCast(world);
        var result = DungeonSpells.Cast(world, _random, _bugs);
        SoundDungeonCast(result.Outcome);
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

    private void SoundDungeonCast(DungeonSpellOutcome outcome)
    {
        if (outcome is DungeonSpellOutcome.NeedWandOrStaff or DungeonSpellOutcome.NoCharge)
        {
            Sound(SpeakerSound.Sweep5e83);
            return;
        }

        if (outcome == DungeonSpellOutcome.NothingReady)
        {
            return;
        }

        Sound(SpeakerSound.Sweep5fc3);
        if (outcome == DungeonSpellOutcome.Failed)
        {
            Sound(SpeakerSound.Sweep5e83);
        }
    }

    private void ChangeLevel(LevelChangeResult result)
    {
        _window.Print(result.Text);
        if (result.Fault is { } fault)
        {
            ShowFault(fault);
            return;
        }

        End(result.End);
    }

    // 115e-12d8: the monsters, the torch, the view, the food and the status panel. A dark turn clears the view (1299) before IT'S DARK!; the turn in which the torch
    // burns out prints its text and draws nothing, so that turn still shows the last view (12ae-12cd, 600d).
    private void EndDungeonTurn(OverworldState world)
    {
        var turn = DungeonTurn.Run(world, _random, _bugs);
        SoundDungeonTurn(turn);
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
        MarkDungeonSeen(world);
        return true;
    }
}
