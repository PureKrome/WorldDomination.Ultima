using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow
{
    private const int MondainPollTicks = 3, DirectionPollTicks = 3, LossTicks = 50;
    private MondainSession? _mondain;
    private MondainAssets? _mondainAssets;
    private string? _mondainLoadError;
    private long _mondainClock, _mondainPolls;
    private long? _mondainLossClock;
    private Keys _mondainPrompt;
    private MondainEquipment? _mondainEquipment;
    private MondainIntro? _mondainIntro;
    private VideoAdapter _mondainAdapter;
    private long? _mondainEndingClock;
    private MondainStats? _mondainStats;
    private int _mondainStatsPage;

    private void AdvanceMondain(OutSession overworld, OutTransfer departure)
    {
        if (_mondainLoadError is not null)
        {
            return;
        }

        if (_mondain is null)
        {
            StartMondain(departure);
            DrawFrame();
            return;
        }

        if (AdvanceMondainFurniture())
        {
            DrawFrame();
        }

        if (_mondainIntro is { IsComplete: false } || _mondainStats is not null)
        {
            return;
        }

        if (_mondain.Outcome is MondainOutcome.Defeat loss)
        {
            _mondainLossClock ??= Stopwatch.GetTimestamp();
            if (BiosTicksSince(_mondainLossClock.Value) >= LossTicks)
            {
                ResumeAfterMondain(overworld, loss);
            }
        }
        else if (_mondain.Ending is { } ending)
        {
            AdvanceMondainEnding(ending);
        }
        else if (_mondain.Outcome is null)
        {
            PollMondain(_mondain);
        }
    }

    // 1ea8 holds the prelude until a key, then 1f31 shows the image for 75 ticks before the restart line.
    private void AdvanceMondainEnding(MondainEnding ending)
    {
        _mondainEndingClock ??= Stopwatch.GetTimestamp();
        var before = ending.Phase;
        // After the 10 ticks DOS polls the keyboard in a busy loop for the modelled 9,998 polls (about 1.04 s).
        if (ending.Expire(BiosTicksSince(_mondainEndingClock.Value)))
        {
            _mondainEndingClock = Stopwatch.GetTimestamp();
        }

        ending.Advance(BiosTicksSince(_mondainEndingClock.Value));
        if (ending.Phase != before)
        {
            DrawFrame();
        }
    }

    private void StartMondain(OutTransfer departure)
    {
        Text = $"Ultima I - MONDAIN ({departure.Handoff.Adapter}, slot {departure.Handoff.Slot})";
        try
        {
            var assets = MondainAssets.Load(departure.Handoff.Adapter, _outAssets.ReadAsset);
            _mondain = MondainSession.StartAt(
                departure,
                assets.Arena,
                TimeProvider.System.GetLocalNow());
            _mondainAssets = assets;
            _mondain.InheritMessageArea(_out?.MessageRows ?? [], _out?.Caps ?? []);
            _mondainAdapter = departure.Handoff.Adapter;
            _mondainIntro = new MondainIntro(departure.Handoff.Adapter);
            _mondainCursorClock = Stopwatch.GetTimestamp();
            _mondainFlashUntil = 0;
            ResetMondainPollClock();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // The entry transfer remains pending. Do not roll back, resume, or retry every timer tick.
            _mondainLoadError = ex.Message;
            Text = "Ultima I - MONDAIN asset load error";
        }
    }

    private void ResumeAfterMondain(OutSession overworld, MondainOutcome.Defeat loss)
    {
        overworld.ResumeFromTransfer(loss.Outlook);
        _mondain = null;
        _mondainAssets = null;
        _mondainLossClock = null;
        _mondainIntro = null;
        _mondainEndingClock = null;
        _mondainStats = null;
        _mondainPrompt = Keys.None;
        _mondainEquipment = null;
        _outClockStart = Stopwatch.GetTimestamp();
        _processedOutTicks = 0;
        Text = $"Ultima I - Overworld ({loss.Outlook.Handoff.Adapter}, slot {loss.Outlook.Handoff.Slot})";
        DrawFrame();
    }

    private void PollMondain(MondainSession encounter)
    {
        bool aiming = _mondainPrompt is Keys.A or Keys.C;
        if (_mondainPrompt == Keys.R && _mondainEquipment is null)
        {
            PollMondainReadyClass(encounter);
            return;
        }

        if (_mondainPrompt != Keys.None && !aiming)
        {
            return;
        }

        long polls = BiosTicksSince(_mondainClock) / (aiming ? DirectionPollTicks : MondainPollTicks);
        long before = _mondainPolls;
        while (_mondainPolls < polls)
        {
            _mondainPolls++;
            if (aiming)
            {
                encounter.PollDirectionPrompt();
            }
            else if (encounter.PollWithoutKey())
            {
                FinishMondainCommand(MondainAction.Passed);
                return;
            }
        }

        if (_mondainPolls != before && _mondainEquipment is null)
        {
            DrawFrame();
        }
    }

    // 4161 polls 4127 up to 1,500 times, three ticks per empty poll, and returns 0; 43c8 then prints "nothing".
    private void PollMondainReadyClass(MondainSession encounter)
    {
        long polls = BiosTicksSince(_mondainClock) / MondainPollTicks;
        while (_mondainPolls < polls)
        {
            _mondainPolls++;
            if (encounter.PollReadyClass())
            {
                FinishMondainCommand(encounter.CancelReady());
                return;
            }
        }
    }

    private static long BiosTicksSince(long start) => (long)((Int128)Stopwatch.GetElapsedTime(start).Ticks * PitFrequency
        / (TimeSpan.TicksPerSecond * BiosDivisor));

    private void ResetMondainPollClock()
    {
        _mondainClock = Stopwatch.GetTimestamp();
        _mondainPolls = 0;
    }

    private void PressMondainKey(Keys keyData)
    {
        if ((keyData & (Keys.Alt | Keys.Control)) != 0)
        {
            return;
        }

        if (_mondainIntro is { IsComplete: false } intro)
        {
            // 3ae2 reads keys until Space or Enter; the arena is drawn afterwards.
            char typed = (keyData & ~Keys.Shift) switch { Keys.Space => ' ', Keys.Enter => '\r', _ => '\0' };
            if (intro.Press(typed))
            {
                ResetMondainPollClock();
                DrawFrame();
            }

            return;
        }

        if (_mondainStats is { } stats)
        {
            // 3ae2 after every Ztats screen: only Space or Enter continues.
            if ((keyData & ~Keys.Shift) is Keys.Space or Keys.Enter)
            {
                _mondainStatsPage++;
                if (_mondainStatsPage >= stats.Pages.Count)
                {
                    _mondainStats = null;

                    // 21d4 runs the redraw, hazard and enemy turn only after the last screen.
                    _mondain?.ResumeAfterZtats();
                    ResetMondainPollClock();
                }

                DrawFrame();
            }

            return;
        }

        if (_mondain is { Ending: { } ending })
        {
            if (_mondainEndingClock is { } started && ending.Press(BiosTicksSince(started)))
            {
                _mondainEndingClock = Stopwatch.GetTimestamp();
                DrawFrame();
            }

            return;
        }

        if (_mondain is not { Outcome: null } encounter)
        {
            return;
        }

        // 20b1's normal-letter entries are uppercased; only unshifted 4/6/8/2 are attack aliases.
        Keys key = keyData & ~Keys.Shift;
        var direction = ToOutDirection(key);
        if (_mondainPrompt != Keys.None)
        {
            ReplyToMondainPrompt(
                encounter,
                key,
                direction);
            return;
        }

        if (direction is { } heading)
        {
            FinishMondainCommand(encounter.Move(heading));
        }
        else if ((key == Keys.A && encounter.AttackNeedsDirection) ||
                 (key == Keys.C && encounter.CastNeedsDirection) || key == Keys.R)
        {
            _mondainPrompt = key;
            encounter.StartReadyPrompt();
            ResetMondainPollClock();
            DrawFrame();
        }
        else if (keyData == key && MondainAttackShortcut(key) is { } attack)
        {
            FinishMondainCommand(encounter.Attack(attack));
        }
        else
        {
            var result = key switch
            {
                Keys.A => encounter.Attack(null),
                Keys.C => encounter.Cast(),
                Keys.G => encounter.Get(),
                Keys.Space => encounter.Pass(),
                Keys.I => encounter.Inform(),
                Keys.N => encounter.Noise(),
                Keys.Z => encounter.Ztats(),
                _ when MondainRefusalFor(key) is { } refusal => encounter.Refuse(refusal),
                _ when IsMondainTypedKey(key) => encounter.Unrecognized(),
                _ => MondainAction.Ignored
            };
            if (result != MondainAction.Ignored)
            {
                FinishMondainCommand(result);
            }
        }
    }

    // The 13 refusal entries of the table at CS:20b1.
    private static MondainRefusal? MondainRefusalFor(Keys key) => key switch
    {
        Keys.B => MondainRefusal.Board,
        Keys.D => MondainRefusal.Drop,
        Keys.E => MondainRefusal.Enter,
        Keys.F => MondainRefusal.Fire,
        Keys.H => MondainRefusal.Hyperjump,
        Keys.K => MondainRefusal.Klimb,
        Keys.O => MondainRefusal.Open,
        Keys.Q => MondainRefusal.Quit,
        Keys.S => MondainRefusal.Steal,
        Keys.T => MondainRefusal.Transact,
        Keys.U => MondainRefusal.Unlock,
        Keys.V => MondainRefusal.View,
        Keys.X => MondainRefusal.Xit,
        _ => null
    };

    // Any DOS keystroke that is not in the table prints "Huh?" (055f); bare modifiers are not keystrokes.
    private static bool IsMondainTypedKey(Keys key) => key is Keys.Escape or Keys.Enter or Keys.Back or Keys.Tab
        or >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.NumPad9
        or >= Keys.F1 and <= Keys.F10 or >= Keys.Oem1 and <= Keys.Oem102 or Keys.Multiply or Keys.Add
        or Keys.Subtract or Keys.Decimal or Keys.Divide;

    private static OutDirection? MondainAttackShortcut(Keys key) => key switch
    {
        Keys.D4 or Keys.NumPad4 => OutDirection.West,
        Keys.D6 or Keys.NumPad6 => OutDirection.East,
        Keys.D8 or Keys.NumPad8 => OutDirection.North,
        Keys.D2 or Keys.NumPad2 => OutDirection.South,
        _ => null
    };

    private void ReplyToMondainPrompt(
        MondainSession encounter,
        Keys key,
        OutDirection? direction)
    {
        if (_mondainPrompt is Keys.A or Keys.C)
        {
            if (direction is not null || IsMondainPromptReply(key))
            {
                FinishMondainCommand(_mondainPrompt == Keys.A ? encounter.Attack(direction) : encounter.Cast(direction));
            }

            return;
        }

        if (_mondainEquipment is not { } equipment)
        {
            _mondainEquipment = key switch
            {
                Keys.W => MondainEquipment.Weapon,
                Keys.A => MondainEquipment.Armour,
                Keys.S => MondainEquipment.Spell,
                _ => null
            };
            if (_mondainEquipment is null && (direction is not null || IsMondainPromptReply(key)))
            {
                FinishMondainCommand(encounter.CancelReady());
            }
            else
            {
                DrawFrame();
            }

            return;
        }

        if (direction is null && !IsMondainPromptReply(key))
        {
            return;
        }

        int? index = key is >= Keys.A and <= Keys.P ? key - Keys.A : null;
        FinishMondainCommand(equipment switch
        {
            MondainEquipment.Weapon => encounter.ReadyWeapon(index),
            MondainEquipment.Armour => encounter.ReadyArmour(index),
            _ => encounter.ReadySpell(index)
        });
    }

    private static bool IsMondainPromptReply(Keys key) => key is Keys.Escape or Keys.Space or Keys.Enter or Keys.Back
        or >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.NumPad9;

    // The session's Log is the DOS message area; the command result needs no host text.
    private void FinishMondainCommand(MondainAction action)
    {
        _mondainPrompt = Keys.None;
        _mondainEquipment = null;
        if (action == MondainAction.Ztats && _mondain?.Stats is { } stats)
        {
            _mondainStats = stats;
            _mondainStatsPage = 0;
        }

        if (_mondain is { } encounter)
        {
            StartMondainFlash(encounter);
        }

        ResetMondainPollClock();
        DrawFrame();
    }

    private void DrawMondainPixels(ReadOnlySpan<int> palette)
    {
        palette = MondainPalette(palette);
        Array.Fill(_rgb, palette[0]);
        if (_mondain is not { } encounter || _mondainAssets is not { } assets)
        {
            return;
        }

        // 1f31 clears the whole 320x200 screen (fill_rect at 1f46) before the 168-row image, so the border goes too.
        if (encounter.Ending is null or { Phase: MondainEndingPhase.Prelude })
        {
            DrawMondainBorder(palette);
        }
        _speaker.Play(encounter.TakeSounds());
        if (_mondainStats is { } stats)
        {
            // 478e clears the arena area (8,8)-(311,151); the inventory is text over the title caps and band.
            DrawMondainStatsFrame(palette, stats.Pages[_mondainStatsPage]);
            DrawMondainPromptMarks(palette, encounter);
            DrawMondainCursor(palette, encounter);
            return;
        }

        if (_mondainIntro is { IsComplete: false } intro)
        {
            // 1de6 runs before the first arena draw (13a3); the status panel is already on screen, and the OUT view
            // around the cleared box stays (MondainFrame.PaintOutView).
            if (_out is { } overworld)
            {
                overworld.DrawView(_outPixels);
                MondainFrame.PaintOutView(_rgb, _outPixels, palette);
            }

            DrawMondainDialogFrame(
                intro.Page!,
                palette);
            DrawMondainPromptMarks(palette, encounter, includeLast: false);
            DrawMondainCursor(palette, encounter);
        }
        else if (encounter.Ending is { Phase: not MondainEndingPhase.Prelude })
        {
            var image = assets.Ending;
            for (int i = 0; i < image.Length; i++)
            {
                _rgb[i] = palette[image[i] == 0 ? 0 : palette.Length - 1];
            }
        }
        else
        {
            DrawMondainArena(
                encounter,
                assets.Tiles,
                palette);
            if (encounter.Ending is { } prelude)
            {
                // 1ea8 plots one pixel at (50, 7) in the bright colour before the box.
                _rgb[MondainEnding.PixelY * _frame.Width + MondainEnding.PixelX] =
                    palette[MondainColours.Bright(_mondainAdapter)];
                DrawMondainDialogFrame(prelude.Dialog, palette);
            }
            else if (encounter.Outcome is MondainOutcome.Defeat)
            {
                DrawMondainDialogFrame(encounter.DefeatDialog, palette);
            }

            if (_mondainEquipment is not null)
            {
                DrawMondainReadyFrame(palette);
            }

            DrawMondainPromptMarks(palette, encounter);
            DrawMondainCursor(palette, encounter);
        }
    }

    // 33f3 at the start of each main-loop pass: the ► marker at column 0 of the message rows that carry one.
    private void DrawMondainPromptMarks(ReadOnlySpan<int> palette, MondainSession encounter, bool includeLast = true)
    {
        for (int row = 0; row < encounter.LogMarks.Count - (includeLast ? 0 : 1); row++)
        {
            if (encounter.LogMarks[row])
            {
                DrawMondainCap(palette, new(0, 21 + row, true));
            }
        }
    }

    // 047d and 0518 clear the box in colour 0; 0423 and 04be draw the outline in the frame colour.
    private void DrawMondainDialogFrame(
        MondainDialog dialog,
        ReadOnlySpan<int> palette)
    {
        var (left, top, right, bottom) = dialog.Clear;
        for (int y = top; y <= bottom; y++)
        {
            _rgb.AsSpan(y * _frame.Width + left, right - left + 1).Fill(palette[0]);
        }

        int frame = palette[MondainColours.Frame(_mondainAdapter)];
        (left, top, right, bottom) = dialog.Frame;
        for (int x = left; x <= right; x++)
        {
            _rgb[top * _frame.Width + x] = frame;
            _rgb[bottom * _frame.Width + x] = frame;
        }

        for (int y = top; y <= bottom; y++)
        {
            _rgb[y * _frame.Width + left] = frame;
            _rgb[y * _frame.Width + right] = frame;
        }
    }

    private void DrawMondainArena(
        MondainSession encounter,
        MondainTiles tiles,
        ReadOnlySpan<int> palette)
    {
        const int border = 8, size = MondainTiles.TileSize;
        for (int y = 0; y < MondainArena.Height; y++)
        {
            for (int x = 0; x < MondainArena.Width; x++)
            {
                var position = new MondainPosition(x, y);
                int tile = encounter.DisplayTileAt(position);
                for (int row = 0; row < size; row++)
                {
                    int start = (y * size + row + border) * _frame.Width + x * size + border;
                    for (int column = 0; column < size; column++)
                    {
                        _rgb[start + column] = palette[tiles.Pixel(
                            tile,
                            column,
                            row)];
                    }
                }
            }
        }
    }

    private void DrawMondainText(Graphics graphics, ReadOnlySpan<int> palette)
    {
        palette = MondainPalette(palette);
        int ink = palette[MondainColours.Text(_mondainAdapter)];
        if (_mondainLoadError is { } error)
        {
            DrawText(graphics, new(1, 1, "Cannot load the finale.", 0), ink);
            string problem = error.ReplaceLineEndings(" ");
            for (int start = 0, row = 3; start < problem.Length && row < 24; start += 38, row++)
            {
                DrawText(graphics, new(1, row, problem.Substring(start, Math.Min(38, problem.Length - start)), 0), ink);
            }
        }
        else if (_mondain is { Ending: { Phase: MondainEndingPhase.Restart } ending })
        {
            // 1f31 clears the whole screen, so only the restart line remains over the image.
            DrawText(graphics, new(4, 24, ending.RestartText, 0), ink);
        }
        else if (_mondain is { Ending: { Phase: MondainEndingPhase.Image } })
        {
            return;
        }
        else if (_mondain is { } encounter)
        {
            if (_mondainStats is { } stats)
            {
                DrawMondainRuns(
                    graphics,
                    palette,
                    stats.Pages[_mondainStatsPage].Runs);
                DrawText(graphics, new(1, 24, stats.Prompt, 0), ink);
            }
            else if (_mondainIntro is { IsComplete: false } intro)
            {
                DrawMondainDialogText(
                    graphics,
                    palette,
                    intro.Page!);
                DrawText(graphics, new(1, 24, intro.Prompt, 0), ink);
            }
            else if (encounter.Ending is { } prelude)
            {
                DrawMondainDialogText(
                    graphics,
                    palette,
                    prelude.Dialog);
            }
            else if (encounter.Outcome is MondainOutcome.Defeat)
            {
                DrawMondainDialogText(
                    graphics,
                    palette,
                    encounter.DefeatDialog);
            }

            // 45a3 draws the status labels before the intro, so they show under the first screens.
            DrawMondainStatus(
                graphics,
                encounter,
                palette);
        }
    }

    private void DrawMondainDialogText(
        Graphics graphics,
        ReadOnlySpan<int> palette,
        MondainDialog dialog)
    {
        DrawMondainRuns(
            graphics,
            palette,
            dialog.Runs);
    }

    private void DrawMondainRuns(
        Graphics graphics,
        ReadOnlySpan<int> palette,
        IReadOnlyList<MondainTextRun> runs)
    {
        foreach (var run in runs)
        {
            int index = run.Colour ?? run.Ink switch
            {
                MondainInk.Bright => MondainColours.Bright(_mondainAdapter),
                MondainInk.Highlight => MondainColours.Highlight(_mondainAdapter),
                _ => MondainColours.Text(_mondainAdapter)
            };
            DrawText(graphics, new(run.Column, run.Row, run.Text, 0), palette[index]);
        }
    }


    private void DrawMondainStatus(
        Graphics graphics,
        MondainSession encounter,
        ReadOnlySpan<int> palette)
    {
        int ink = palette[MondainColours.Text(_mondainAdapter)];
        // 4437 and 44a2 switch to the low-value colour below 100.
        int low = palette[MondainColours.Highlight(_mondainAdapter)];
        // 3c7c leaves the newest line on row 23 and the cursor on row 24, where an open prompt is printed.
        string? prompt = _mondainPrompt switch
        {
            Keys.A => encounter.AttackPrompt,
            Keys.C => encounter.CastPrompt,
            Keys.R => encounter.ReadyPromptFor(_mondainEquipment),
            _ => null
        };
        for (int row = 0; row < encounter.Log.Count; row++)
        {
            string text = row == encounter.Log.Count - 1 && prompt is not null ? prompt : encounter.Log[row];
            DrawText(graphics, new(1, 21 + row, text[..Math.Min(text.Length, 30)], 0), ink);
        }

        // 45a3 prints the ported labels (MondainText) at column 31, then 390f the values at column 36, width 4.
        DrawText(graphics, new(31, 21, encounter.HitsLabel, 0), ink);
        DrawText(graphics, new(36, 21, $"{encounter.Health,4}", 0), encounter.Health < 100 ? low : ink);
        DrawText(graphics, new(31, 22, encounter.FoodLabel, 0), ink);
        DrawText(graphics, new(36, 22, $"{encounter.Food,4}", 0), encounter.Food < 100 ? low : ink);
        DrawText(graphics, new(31, 23, encounter.ExperienceLabel, 0), ink);
        DrawText(graphics, new(36, 23, $"{encounter.Experience,4}", 0), ink);
        DrawText(graphics, new(31, 24, encounter.CoinLabel, 0), ink);
        DrawText(graphics, new(36, 24, $"{encounter.Coins,4}", 0), ink);
        if (_mondainEquipment is { } kind)
        {
            DrawMondainEquipment(
                graphics,
                encounter,
                kind,
                ink);
        }
    }

    private void DrawMondainEquipment(
        Graphics graphics,
        MondainSession encounter,
        MondainEquipment kind,
        int ink)
    {
        // 418a draws " Ready " between the caps; the area itself is cleared with the pixels.
        DrawText(graphics, new(17, 0, encounter.ReadyTitle, 0), ink);
        // 420b centres the owned rows around row 10 at column 15.
        var lines = Enumerable.Range(0, 16).Select(index => encounter.ReadyLine(kind, index)).OfType<string>().ToList();
        for (int shown = 0; shown < lines.Count; shown++)
        {
            DrawText(graphics, new(15, 10 - lines.Count / 2 + shown, lines[shown], 0), ink);
        }
    }
}
