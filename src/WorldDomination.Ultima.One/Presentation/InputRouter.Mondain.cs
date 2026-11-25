using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class InputRouter
{
    /// <summary>The key that opened the open MONDAIN prompt (A, C or R), or <see cref="HostKey.None"/>.</summary>
    public HostKey MondainPrompt { get; private set; }

    /// <summary>The equipment list the ready (R) prompt is on, or null while it still asks which kind.</summary>
    public MondainEquipment? MondainEquipment { get; private set; }

    /// <summary>The Ztats screens being shown, or null.</summary>
    public MondainStats? MondainStats { get; private set; }

    /// <summary>The Ztats screen on show.</summary>
    public int MondainStatsPage { get; private set; }

    /// <summary>Forgets the prompt, equipment and Ztats state (an encounter ends).</summary>
    public void ResetMondain()
    {
        MondainStats = null;
        MondainPrompt = HostKey.None;
        MondainEquipment = null;
    }

    /// <summary>The prompt closes and the command's flash and poll restart; call after a command finishes.</summary>
    public void FinishMondainCommand(MondainAction action)
    {
        MondainPrompt = HostKey.None;
        MondainEquipment = null;
        if (action == MondainAction.Ztats && host.Mondain?.Stats is { } stats)
        {
            MondainStats = stats;
            MondainStatsPage = 0;
        }

        if (host.Mondain is { } encounter)
        {
            host.StartMondainFlash(encounter);
        }

        host.RestartMondainPollClock();
        host.Redraw();
    }

    private void PressMondainKey(HostKeyEvent e)
    {
        if (e.HasAltOrControl)
        {
            return;
        }

        if (host.MondainIntro is { IsComplete: false } intro)
        {
            // 3ae2 reads keys until Space or Enter; the arena is drawn afterwards.
            char typed = e.Key switch { HostKey.Space => ' ', HostKey.Enter => '\r', _ => '\0' };
            if (intro.Press(typed))
            {
                host.RestartMondainPollClock();
                host.Redraw();
            }

            return;
        }

        if (MondainStats is { } stats)
        {
            // 3ae2 after every Ztats screen: only Space or Enter continues.
            if (e.Key is HostKey.Space or HostKey.Enter)
            {
                MondainStatsPage++;
                if (MondainStatsPage >= stats.Pages.Count)
                {
                    MondainStats = null;

                    // 21d4 runs the redraw, hazard and enemy turn only after the last screen.
                    host.Mondain?.ResumeAfterZtats();
                    host.RestartMondainPollClock();
                }

                host.Redraw();
            }

            return;
        }

        if (host.Mondain is { Ending: { } ending })
        {
            if (host.MondainEndingTicks is { } ticks && ending.Press(ticks))
            {
                host.RestartMondainEndingClock();
                host.Redraw();
            }

            return;
        }

        if (host.Mondain is not { Outcome: null } encounter)
        {
            return;
        }

        // 20b1's normal-letter entries are uppercased; only unshifted 4/6/8/2 are attack aliases.
        HostKey key = e.Key;
        var direction = ToOutDirection(key);
        if (MondainPrompt != HostKey.None)
        {
            ReplyToMondainPrompt(encounter, key, direction);
            return;
        }

        if (direction is { } heading)
        {
            FinishMondainCommand(encounter.Move(heading));
        }
        else if ((key == HostKey.A && encounter.AttackNeedsDirection) ||
                 (key == HostKey.C && encounter.CastNeedsDirection) || key == HostKey.R)
        {
            MondainPrompt = key;
            encounter.StartReadyPrompt();
            host.RestartMondainPollClock();
            host.Redraw();
        }
        else if (e.Modifiers == HostModifiers.None && ToAttackShortcut(key) is { } attack)
        {
            FinishMondainCommand(encounter.Attack(attack));
        }
        else
        {
            var result = key switch
            {
                HostKey.A => encounter.Attack(null),
                HostKey.C => encounter.Cast(),
                HostKey.G => encounter.Get(),
                HostKey.Space => encounter.Pass(),
                HostKey.I => encounter.Inform(),
                HostKey.N => encounter.Noise(),
                HostKey.Z => encounter.Ztats(),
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
    private static MondainRefusal? MondainRefusalFor(HostKey key) => key switch
    {
        HostKey.B => MondainRefusal.Board,
        HostKey.D => MondainRefusal.Drop,
        HostKey.E => MondainRefusal.Enter,
        HostKey.F => MondainRefusal.Fire,
        HostKey.H => MondainRefusal.Hyperjump,
        HostKey.K => MondainRefusal.Klimb,
        HostKey.O => MondainRefusal.Open,
        HostKey.Q => MondainRefusal.Quit,
        HostKey.S => MondainRefusal.Steal,
        HostKey.T => MondainRefusal.Transact,
        HostKey.U => MondainRefusal.Unlock,
        HostKey.V => MondainRefusal.View,
        HostKey.X => MondainRefusal.Xit,
        _ => null
    };

    // Any DOS keystroke that is not in the table prints "Huh?" (055f); bare modifiers are not keystrokes.
    private static bool IsMondainTypedKey(HostKey key) => key is HostKey.Escape or HostKey.Enter or HostKey.Back or HostKey.Tab
        or >= HostKey.A and <= HostKey.Z or >= HostKey.D0 and <= HostKey.D9 or >= HostKey.NumPad0 and <= HostKey.NumPad9
        or >= HostKey.F1 and <= HostKey.F10 or >= HostKey.Oem1 and <= HostKey.Oem102 or HostKey.Multiply or HostKey.Add
        or HostKey.Subtract or HostKey.Decimal or HostKey.Divide;

    private void ReplyToMondainPrompt(MondainSession encounter, HostKey key, OutDirection? direction)
    {
        if (MondainPrompt is HostKey.A or HostKey.C)
        {
            if (direction is not null || IsMondainPromptReply(key))
            {
                FinishMondainCommand(MondainPrompt == HostKey.A ? encounter.Attack(direction) : encounter.Cast(direction));
            }

            return;
        }

        if (MondainEquipment is not { } equipment)
        {
            MondainEquipment = key switch
            {
                HostKey.W => Domain.Mondain.MondainEquipment.Weapon,
                HostKey.A => Domain.Mondain.MondainEquipment.Armour,
                HostKey.S => Domain.Mondain.MondainEquipment.Spell,
                _ => null
            };
            if (MondainEquipment is null && (direction is not null || IsMondainPromptReply(key)))
            {
                FinishMondainCommand(encounter.CancelReady());
            }
            else
            {
                host.Redraw();
            }

            return;
        }

        if (direction is null && !IsMondainPromptReply(key))
        {
            return;
        }

        int? index = key is >= HostKey.A and <= HostKey.P ? key - HostKey.A : null;
        FinishMondainCommand(equipment switch
        {
            Domain.Mondain.MondainEquipment.Weapon => encounter.ReadyWeapon(index),
            Domain.Mondain.MondainEquipment.Armour => encounter.ReadyArmour(index),
            _ => encounter.ReadySpell(index)
        });
    }

    private static bool IsMondainPromptReply(HostKey key) => key is HostKey.Escape or HostKey.Space or HostKey.Enter or HostKey.Back
        or >= HostKey.A and <= HostKey.Z or >= HostKey.D0 and <= HostKey.D9 or >= HostKey.NumPad0 and <= HostKey.NumPad9;
}
