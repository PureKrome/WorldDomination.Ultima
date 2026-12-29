using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Spells;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>The command loop of the world (<c>086f-0a2f</c>) and the tails every command ends in (<c>0a30</c>, <c>0a33</c>). Evidence: docs/ultima2/exe/ULTIMAII-textwindow.md.</summary>
public sealed partial class GameSession
{
    private const string PromptText = "CMD: ";
    private const string PassText = "PASS";
    private const byte SpaceBarKey = (byte)' ';
    private const byte FirstLetter = (byte)'A';
    private const byte LastLetter = (byte)'Z';
    private const byte AttackKey = (byte)'A';
    private const byte EnterKey = (byte)'E';
    private const byte LaunchKey = (byte)'L';
    private const byte NegateKey = (byte)'N';
    private const byte TransactKey = (byte)'T';
    private const byte QuitSaveKey = (byte)'Q';
    private const byte ZtatusKey = (byte)'Z';
    private const byte CastKey = (byte)'C';
    private const byte MagicKey = (byte)'M';
    private const byte FireKey = (byte)'F';
    private const byte FirstDigit = (byte)'0';
    private const byte LastDigit = (byte)'9';
    private const byte LastTownMap = 3;
    private const byte HorseAvatar = 0x22;

    private const string AttackText = "ATTACK--";
    private const string NeedWandText = "\nNEED WAND OR STAFF!";
    private const string NoSpellText = "\nNO SPELL!";
    private const string SpellFailedText = "-FAILED!";

    // Table entries 0x24 to 0x2d at CS:4c60, which 508c prints for the readied spell.
    private static readonly string[] SpellNames =
        ["NONE", "LIGHT", "DOWN LADDER", "UP LADDER", "PASSWALL", "SURFACE", "PRAYER", "MAGIC MISSILE", "BLINK", "KILL"];

    // What the running command does with the next key; null at the CMD: prompt.
    private Action<byte>? _prompt;
    private bool _promptTimesOut;
    private double _waited;
    private double? _pause;

    private void RunWorld(double microseconds)
    {
        _world!.RecordSpeed(_speed.Value); // Ctrl+Left and Ctrl+Right change [74] in the record (4f8e-4fb0).
        if (_pause is double left)
        {
            // A wait that reads no key: a sleeping turn (08a0-08c5) or the pause after a TLK line (4211-4221). The command ends after it.
            _pause = left - microseconds;
            if (_pause <= 0)
            {
                _pause = null;
                EndCommand();
            }

            return;
        }

        byte? key = _keys.Read();
        if (key is null)
        {
            Wait(microseconds);
        }
        else if (_prompt is not null)
        {
            _prompt(key.Value);
        }
        else
        {
            Dispatch(key.Value);
        }
    }

    // The waits that end by themselves: the main loop's idle PASS (08ff-0933), the dungeon's and the direction read's (2389-2392).
    private void Wait(double microseconds)
    {
        if (_prompt is null && !InDungeon)
        {
            WaitAtPrompt(microseconds);
            return;
        }

        _waited += microseconds;
        if (_prompt is null)
        {
            // 27fb-282f: the dungeon's own wait; its PASS costs no extra food.
            if (_waited >= CommandTiming.DungeonIdlePassMicroseconds(_speed))
            {
                Move(_world!, DungeonMove.Pass(_world!));
            }
        }
        else if (_promptTimesOut && _waited >= CommandTiming.DirectionMicroseconds)
        {
            _window.Print(PassText);
            Refuse();
        }
    }

    // 086f-08c5: the prompt, then a sleeping player's turn.
    private void StartCommandLine()
    {
        _prompt = null;
        _waited = 0;
        _window.Print(PromptText);
        if (InDungeon)
        {
            // 27c1-27ee: the dungeon's sleeping turn has its own shorter wait.
            if (DungeonMove.TakeSleepTurn(_world!) is { } asleep)
            {
                _window.Print(asleep.Text);
                Pause(CommandTiming.DungeonSleepMicroseconds);
            }
        }
        else
        {
            IdleLoop.Start(); // 0887-089d, before the sleeping turn's test.
            if (_world!.ActionBlockTimer != 0)
            {
                _window.Print(new string('Z', CommandTiming.SleepLength));
                Pause(CommandTiming.SleepMicroseconds);
            }
        }
    }

    private void Pause(double microseconds)
    {
        _prompt = null;
        _pause = microseconds;
    }

    // 0939-0a2e: the directions, the space bar, then the letters' table; any other key is illegal.
    private void Dispatch(byte key)
    {
        var world = _world!;
        if (InDungeon)
        {
            DispatchDungeon(world, key);
            return;
        }

        world.RecordKey(key); // 0936.
        if (ToDirection(key) is Direction direction)
        {
            Step(world, direction);
            return;
        }

        if (key == SpaceBarKey)
        {
            PassWithFood();
            return;
        }

        if (key < FirstLetter || key > LastLetter)
        {
            world.ClearStepToggle();
            _window.Print("-ILLEGAL COMMAND!");
            Refuse();
            return;
        }

        Action<OverworldState>? command = key switch
        {
            AttackKey => Attack,
            CastKey => Cast,
            _ => Letter(key)
        };
        if (command is not null)
        {
            world.ClearStepToggle();
            command(world);
        }
    }

    // The letters whose handler is the same on every map.
    private Action<OverworldState>? Letter(byte key) => key switch
    {
        FireKey => Fire,
        MagicKey => Magic,
        EnterKey => Enter,
        LaunchKey => Launch,
        NegateKey => Negate,
        TransactKey => Transact,
        QuitSaveKey => QuitSave,
        ZtatusKey => Ztatus,
        DescendKey => world => ChangeLevel(DungeonLevels.Descend(world)),
        KlimbKey => world => ChangeLevel(DungeonLevels.Klimb(world)),
        IgniteKey => world => Finish(IgniteCommand.Run(world)),
        XitKey => world => Finish(XitCommand.Run(world)),
        _ => TrackB(key)
    };

    // 094f-09f1 with 2423: the word, the texts of the tile rules, then moved or --INVALID MOVE! (0a05, ending through 0a30).
    private void Step(OverworldState world, Direction direction)
    {
        _window.Print(DirectionWord(direction));
        var result = world.Step(direction);
        if (result.Outcome == StepOutcome.Faulted)
        {
            ShowFault(result.Fault!);
            return;
        }

        SoundStep(world, result.Effects);
        if (result.Effects.HasFlag(StepEffects.RingFieldCrossed))
        {
            _window.Print("\nRING PROTECTS FROM FIELD!");
        }

        if (result.Effects.HasFlag(StepEffects.RingFieldBurned))
        {
            _window.Print("\nFIELD CAUSES 1000 DAMAGE!");
        }

        if (result.Effects.HasFlag(StepEffects.MovementTimerBlocked))
        {
            _window.Print("--PARALIZED!\n");
        }

        switch (result.Outcome)
        {
            case StepOutcome.Died:
                ShowDeath(world);
                break;
            case StepOutcome.Blocked:
                _window.Print("--INVALID MOVE!");
                Refuse();
                break;
            default:
                EndCommand();
                break;
        }
    }

    // 2b8f-2e13: the paralysis test comes before the direction read.
    private void Attack(OverworldState world)
    {
        _window.Print(AttackText);
        if (world.AttackBlockTimer != 0)
        {
            _window.Print("PARALIZED!");
            Refuse();
            return;
        }

        AskDirection(direction => Resolve(world, PlayerAttack.Attack(world, direction, _random, _bugs), direction, CombatTexts.Attack, SpeakerSound.Sweep5fe0));
    }

    // 35c1-3619: only the ship fires.
    private void Fire(OverworldState world)
    {
        _window.Print("FIRE");
        if (!ShipFire.CanFire(world))
        {
            _window.Print(" WHAT?");
            Refuse();
            return;
        }

        _window.Print(" DIRECT-");
        AskDirection(direction => Resolve(world, ShipFire.Fire(world, direction, _random), direction, CombatTexts.Fire, SpeakerSound.Sweep5eac));
    }

    private void Resolve(OverworldState world, CombatStep step, Direction direction, Func<CombatEvent, string> text, SpeakerSound swing)
    {
        SoundCombatHoldingView(swing, SpeakerSound.Sweep5ed7, direction, step.Events);
        foreach (var e in step.Events)
        {
            _window.Print(text(e));
        }

        // 2ccd: killing Minax calls 72a0, which never comes back to the turn (0a33); nothing else of the kill is done.
        if (step.Events.Any(e => e.Kind == CombatEventKind.MinaxKilled))
        {
            StartEnding(world);
            return;
        }

        EndCommand();
    }

    // 3b92-3bcb with 2028: the digit is echoed with a new line. There is no map test, so a tower or dungeon runs it too.
    private void Magic(OverworldState world)
    {
        _window.Print("MAGIC SPELL READY #");
        _promptTimesOut = false;
        _prompt = key =>
        {
            if (key < FirstDigit || key > LastDigit)
            {
                return;
            }

            int digit = key - FirstDigit;
            SpellCasting.ReadySpell(world, digit);
            _window.Print((char)key + "\nSPELL READY => " + SpellNames[digit]);
            EndCommand();
        };
    }

    // 310b-315a, the same on every map: the word and the readied spell's name.
    private void PrintCast(OverworldState world)
    {
        int spell = SpellCasting.ReadiedSpell(world);
        _window.Print("CAST-" + (spell < SpellNames.Length ? SpellNames[spell] : string.Empty));
    }

    // 310b-31df: the spell's name, then what happened.
    private void Cast(OverworldState world)
    {
        PrintCast(world);
        var outcome = SpellCasting.Cast(world);
        SoundCast(outcome);
        _window.Print(outcome switch
        {
            SpellCastOutcome.NeedWandOrStaff => NeedWandText,
            SpellCastOutcome.NoCharge => NoSpellText,
            SpellCastOutcome.Failed => SpellFailedText,
            _ => string.Empty
        });
        EndCommand();
    }

    // 317f and 31aa are 5e83; a charge that is taken sounds 5fc3 (31b0), then, outside a tower or dungeon, the failure's 5e83 (31dc).
    private void SoundCast(SpellCastOutcome outcome)
    {
        switch (outcome)
        {
            case SpellCastOutcome.NeedWandOrStaff or SpellCastOutcome.NoCharge:
                Sound(SpeakerSound.Sweep5e83);
                break;
            case SpellCastOutcome.Failed:
                Sound(SpeakerSound.Sweep5fc3);
                Sound(SpeakerSound.Sweep5e83);
                break;
        }
    }

    // 2362-23ae: other keys are ignored and the time-out keeps counting; the direction's word is printed.
    private void AskDirection(Action<Direction> then)
    {
        _waited = 0;
        _promptTimesOut = true;
        _prompt = key =>
        {
            if (ToDirection(key) is not Direction direction)
            {
                return;
            }

            _prompt = null;
            _window.Print(DirectionWord(direction));
            then(direction);
        };
    }

    // 0942-0948 and 0901-0907 to 090c: PASS, then the food it costs.
    private void PassWithFood()
    {
        var world = _world!;
        world.ClearStepToggle();
        _window.Print(PassText);
        if (!world.ConsumePassFood())
        {
            ShowDeath(world);
            return;
        }

        EndCommand();
    }

    // 0a30: the beep (5c95), then 0a33.
    private void Refuse()
    {
        Sound(SpeakerSound.Beep);
        EndCommand();
    }

    // 0a33-0c5f: a new line, then on maps 0-3 the monsters, the status panel, the rest of the turn and the next prompt; maps 4 and 5 have their own turn (115e).
    private void EndCommand()
    {
        var world = _world!;
        _prompt = null;
        _window.NewLine();
        if (InDungeon)
        {
            _cells.Reset(); // The first-person view takes the screen; the map is drawn whole again on the way out.
            EndDungeonTurn(world);
            return;
        }

        var turn = MonsterTurn.Run(world, _random);
        SoundMonsterTurn(turn);
        foreach (var e in turn.Events)
        {
            _window.Print(CombatTexts.MonsterTurn(e));
        }

        if (turn.Died)
        {
            // A death by the turn's damage comes after the view is drawn (0baf, then 0c00 and 0c1a to 0c62); one in the monster loop does not.
            if (turn.ReachedTail)
            {
                world.RefreshView();
                RedrawView();
            }

            ShowDeath(world);
            return;
        }

        var fault = world.EndTurn();
        world.RefreshView();
        RedrawView(); // 0baf, before the next prompt rotates the tiles.
        if (fault is not null)
        {
            ShowFault(fault);
            return;
        }

        _window.DrawStatus(world.ToPlayerRecord());
        StartCommandLine();
    }

    // player_dies (0c62): draw_status_panel (0c7f) leaves the cursor at column 0, row 23; print_inline_text (0c82) prints three new lines, then
    // print_player_name (507a), " IS DEAD!" and a new line (0c8c).
    private void ShowDeath(OverworldState world)
    {
        _stage = Stage.Dead;
        var record = world.ToPlayerRecord();
        _window.DrawStatus(record);
        _window.Print("\n\n\n" + record.Name + " IS DEAD!\n");
    }

    private static Direction? ToDirection(byte key) => key switch
    {
        KeyReader.North => Direction.North,
        KeyReader.South => Direction.South,
        KeyReader.East => Direction.East,
        KeyReader.West => Direction.West,
        _ => null,
    };

    private static string DirectionWord(Direction direction) => direction switch
    {
        Direction.North => "NORTH",
        Direction.South => "SOUTH",
        Direction.East => "EAST",
        _ => "WEST"
    };
}
