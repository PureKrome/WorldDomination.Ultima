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
}
