using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The commands without the dungeon (B, G, H, J, O, P, R, S, U, V, W, Y) on their keys. The rules and texts are <c>Two.Domain/Commands</c>; this class asks for the direction
/// and digit keys and ends each command as its <see cref="CommandEnd"/> says. Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public sealed partial class GameSession
{
    // Map rows per key press when the helm's map scrolls (owner, 2026-12-24).
    private const int HelmScrollRows = 4;

    private int _helmRow;

    private Action<OverworldState>? TrackB(byte key) => key switch
    {
        (byte)'B' => world => Finish(BoardCommand.Run(world)),
        (byte)'G' => world => Finish(GetCommand.Run(world, _random)),
        (byte)'H' => _ => Finish(HyperspaceCommand.Run()),
        (byte)'J' => _ => Finish(JumpCommand.Run()),
        (byte)'O' => Offer,
        (byte)'P' => _ => Finish(PassCommand.Run()),
        (byte)'R' => ReadyWeapon,
        (byte)'S' => Steal,
        (byte)'U' => Unlock,
        (byte)'V' => View,
        (byte)'W' => WearArmour,
        (byte)'Y' => _ => Yell(),
        _ => null
    };

    // 0a30 beeps and falls into 0a33; a read outside the map is refused (D16) and ends the same way.
    private void Finish(CommandResult result, int printed = 0)
    {
        _window.Print(result.Text[printed..]);
        if (result.End == CommandEnd.Beeped)
        {
            Refuse();
        }
        else
        {
            EndCommand();
        }
    }

    // The words before the direction read; the command's own text starts with them and the direction's word, which are already on the screen.
    private void WithDirection(string prompt, Action<Direction, int> then)
    {
        _window.Print(prompt);
        AskDirection(direction => then(direction, prompt.Length + DirectionWord(direction).Length));
    }

    // 2028: a digit key, echoed with a new line by the command's text.
    private void AskDigit(Action<int> then)
    {
        _promptTimesOut = false;
        _prompt = key =>
        {
            if (key >= FirstDigit && key <= LastDigit)
            {
                _prompt = null;
                then(key - FirstDigit);
            }
        };
    }

    private void ReadyWeapon(OverworldState world)
    {
        _window.Print(ReadyWeaponCommand.Menu);
        AskDigit(digit => Finish(ReadyWeaponCommand.Run(world, digit), ReadyWeaponCommand.Menu.Length));
    }

    private void WearArmour(OverworldState world)
    {
        _window.Print(WearArmourCommand.Menu);
        AskDigit(digit => Finish(WearArmourCommand.Run(world, digit), WearArmourCommand.Menu.Length));
    }

    private void Unlock(OverworldState world) =>
        WithDirection(UnlockCommand.Prompt, (direction, printed) => Finish(UnlockCommand.Run(world, direction), printed));

    private void Steal(OverworldState world) =>
        WithDirection(StealCommand.Prompt, (direction, printed) =>
        {
            // 3f91: the slot 113a flags is [20], the high byte of the empty polls the direction read counted.
            Finish(StealCommand.Run(world, direction, _random, CommandTiming.DirectionPollCountHigh(_waited)), printed);
        });

    private void Offer(OverworldState world) =>
        WithDirection(OfferCommand.Prompt, (direction, printed) =>
        {
            var offer = OfferCommand.Start(world, direction, _random, _bugs);
            _window.Print(offer.TakeText()[printed..]);
            if (offer.Prompting != OfferPrompt.Digit)
            {
                EndCommand();
                return;
            }

            _promptTimesOut = false;
            _prompt = key =>
            {
                offer.Answer(key);
                if (offer.Prompting == OfferPrompt.None)
                {
                    Finish(new CommandResult(offer.TakeText(), offer.End));
                }
            };
        });

    // 3dc7-3e4d: the game goes on after a save.
    private void QuitSave(OverworldState world)
    {
        var result = QuitSaveCommand.Run(world);
        if (result.Fault is { } fault)
        {
            ShowFault(fault);
            return;
        }

        Finish(result);
    }

    private void Yell()
    {
        var yell = YellSession.Start();
        _window.Print(yell.TakeText());
        _promptTimesOut = false;
        _prompt = key =>
        {
            yell.Answer(key);
            _window.Print(yell.TakeText());
            if (yell.Done)
            {
                EndCommand();
            }
        };
    }

    // 4568-48ca: the status screen in text mode until a key.
    private void Ztatus(OverworldState world)
    {
        _status.Reset();
        _status.LeftMargin = ZtatusCommand.LeftMargin;
        _status.Width = ZtatusCommand.Width;
        foreach (var block in ZtatusCommand.Run(world.ToPlayerRecord()))
        {
            _status.SetCursor(block.Column, block.Row);
            _status.Print(block.Text.Replace('\n', '\r'));
        }

        _stage = Stage.Status;
        _keys.Clear();
    }

    // 48c4-48ca: back in graphics mode (a mode set, so the picture is blank) the command window is empty; the status panel is drawn again and the turn runs.
    private void CloseZtatus()
    {
        _stage = Stage.World;
        _video.Clear();
        _cells.Reset(); // 4a5e.
        _window.Reset();
        _window.DrawStatus(_world!.ToPlayerRecord());
        EndCommand();
    }

    // 437e-43f0: the map stays until a key, then the turn ends.
    private void View(OverworldState world)
    {
        var result = ViewCommand.Run(world);
        if (!result.Viewed)
        {
            Finish(result);
            return;
        }

        _window.Print(result.Text);
        _video.Clear();
        _helmRow = 0;
        HelmMap.Draw(_video, world.Map, _helmRow);
        RevealWorld(world);
        _loadedPicture = null;
        _stage = Stage.Viewing;
        _keys.Clear();
    }

    // 43cf-43d5: any key closes the helm's map. With the extra on (U2-G4) the up and down arrows scroll it instead, also at its ends.
    private void RunView()
    {
        if (_keys.Read() is not byte key)
        {
            return;
        }

        if (_enhancements.ScrollHelmMap && key is (KeyReader.North or KeyReader.South))
        {
            int step = key == KeyReader.North ? -HelmScrollRows : HelmScrollRows;
            _helmRow = Math.Clamp(_helmRow + step, 0, HelmMap.LastFirstRow);
            HelmMap.Draw(_video, _world!.Map, _helmRow);
            return;
        }

        _stage = Stage.World;
        _cells.Reset(); // 43d7.
        EndCommand();
    }
}
