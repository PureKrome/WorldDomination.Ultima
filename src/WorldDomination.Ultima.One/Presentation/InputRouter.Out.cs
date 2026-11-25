using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class InputRouter
{
    // The BIOS keyboard buffer: keys typed during an attack animation or an ac2b wait are read one after the other once it ends.
    private readonly OutKeyBuffer<OutTypedKey> _outTypeAhead = new();

    private readonly record struct OutTypedKey(HostKeyEvent Key, char Text, bool IsText);

    /// <summary>Forgets every key typed ahead (OUT starts or restarts).</summary>
    public void ClearOutTypeAhead() => _outTypeAhead.Clear();

    /// <summary>Reads the typed-ahead keys once the session stops animating.</summary>
    public void DrainOutTypeAhead(OutSession session)
    {
        while (!session.IsAnimating && !session.IsDead && _outTypeAhead.TryDequeue(out var typed))
        {
            if (typed.IsText)
            {
                DispatchOutText(session, typed.Text);
            }
            else
            {
                _ = DispatchOutKey(session, typed.Key);
            }
        }
    }

    private bool PressOutKey(OutSession session, HostKeyEvent key)
    {
        HostKey letter = key.Key;
        bool isCommandKey = ToOutDirection(letter) is not null || ToAttackShortcut(key.Bare) is not null
            || letter is HostKey.A or HostKey.C or HostKey.E or HostKey.F or HostKey.Q or HostKey.Space
                or HostKey.Escape or HostKey.Enter or HostKey.Back
            // Outside a dungeon, I, K, O, U (and G, H, V) arrive as text and run through OutSession.Interact.
            || session.Zone == OutZone.Dungeon && letter is HostKey.I or HostKey.K or HostKey.O or HostKey.U;
        if (!isCommandKey)
        {
            // Ordinary printable input is dispatched by PressText, not by its key-down message.
            return false;
        }

        host.AdvanceOut(session);
        if (session.IsDead)
        {
            return false;
        }

        if (session.IsAnimating)
        {
            // DOS leaves the key in the BIOS buffer; it is read once the sound or ac2b wait returns.
            _ = _outTypeAhead.TryEnqueue(new(key, '\0', false));
            return true;
        }

        return DispatchOutKey(session, key);
    }

    private bool DispatchOutKey(OutSession session, HostKeyEvent key)
    {
        HostKey letter = key.Key;
        if (session.IsInteracting)
        {
            char reply = letter switch
            {
                HostKey.Enter => '\r',
                HostKey.Back => '\b',
                HostKey.Escape => '\u001b',
                HostKey.Space => ' ',
                HostKey.Left => '\u0001',
                HostKey.Right => '\u0002',
                HostKey.Up => '\u0003',
                HostKey.Down => '\u0004',
                _ => '\0'
            };
            return reply != '\0' && PressOutInteraction(session, reply);
        }

        if (session.IsAiming)
        {
            var aim = ToOutDirection(letter);
            if (aim is null && letter is not (HostKey.Escape or HostKey.Enter or HostKey.Back or HostKey.Q))
            {
                // Printable replies arrive through PressText. Function and OS keys do not cancel aim.
                return false;
            }

            FinishAim(session, aim);
        }
        else if (session.Zone != OutZone.Dungeon &&
            (letter == HostKey.A || ToAttackShortcut(key.Bare) is not null))
        {
            _ = session.BeginAttack(ToAttackShortcut(key.Bare));
        }
        else if (letter == HostKey.C && session.Zone != OutZone.Dungeon)
        {
            _ = session.BeginCast();
        }
        else if (letter == HostKey.F)
        {
            _ = session.BeginFire();
        }
        else if (letter == HostKey.E)
        {
            // The two host-only notices are for cases the port does not run; DOS has no text for them.
            switch (session.Enter())
            {
                case OutEnterResult.OtherLocation:
                    session.Notice("Location not supported.");
                    break;
                case OutEnterResult.Unavailable unavailable:
                    session.Notice(unavailable.Problem);
                    break;
            }
        }
        else if (letter == HostKey.Q)
        {
            string? problem = session.Save();
            if (problem is not null && session.Zone == OutZone.Overworld)
            {
                // Save failed is host-only: DOS has no failure text for 5b0e.
                session.Notice("Save failed.");
                host.ShowOutSaveError(problem);
                return true;
            }
        }
        else if (session.Zone == OutZone.Dungeon && ToDungeonCommand(letter) is { } command)
        {
            NoticeStalledRoll(session, session.NavigateDungeon(command));
        }
        else if (session.Zone == OutZone.Dungeon && ToAttackShortcut(key.Bare) is not null)
        {
            NoticeStalledRoll(session, session.NavigateDungeon(DungeonCommand.Attack));
        }
        else if (session.Zone != OutZone.Dungeon && ToOutDirection(key.Bare) is { } direction)
        {
            _ = session.Move(direction);
        }
        else if (letter == HostKey.Space && session.Pass())
        {
            // 16c1: the line is OutSession.CommandLine.
        }
        else
        {
            return false;
        }

        host.Redraw();
        return true;
    }

    private static void FinishAim(OutSession session, OutDirection? aim)
    {
        if (session.IsCasting)
        {
            _ = session.FinishCast(aim);
        }
        else
        {
            _ = session.FinishAttack(aim);
        }
    }

    private static DungeonCommand? ToDungeonCommand(HostKey key) => key switch
    {
        HostKey.Up => DungeonCommand.Forward,
        HostKey.Left => DungeonCommand.TurnLeft,
        HostKey.Right => DungeonCommand.TurnRight,
        HostKey.Down => DungeonCommand.TurnAround,
        HostKey.Space => DungeonCommand.Pass,
        HostKey.I => DungeonCommand.Search,
        HostKey.K => DungeonCommand.Climb,
        HostKey.A => DungeonCommand.Attack,
        HostKey.O => DungeonCommand.Open,
        HostKey.U => DungeonCommand.Unlock,
        HostKey.C => DungeonCommand.Cast,
        _ => null
    };

    // The command words are DOS texts (OutSession.CommandLine); only the stalled damage roll is a host notice.
    private static void NoticeStalledRoll(OutSession session, DungeonCommandResult result)
    {
        if (result == DungeonCommandResult.StalledRoll)
        {
            session.Notice("Damage roll cannot finish.");
        }
    }

    private void PressOutText(OutSession session, char key)
    {
        host.AdvanceOut(session);
        if (session.IsAnimating)
        {
            _ = _outTypeAhead.TryEnqueue(new(default, key, true)); // Left in the BIOS buffer, as for command keys.
            return;
        }

        DispatchOutText(session, key);
    }

    private void DispatchOutText(OutSession session, char key)
    {
        if (session.IsAiming)
        {
            FinishAim(session, null);
        }
        else if (PressOutInteraction(session, key))
        {
            return;
        }
        else if (char.ToUpperInvariant(key) == 'N' && session.ToggleSound() is not null)
        {
            // 58bd: DS:0d05 and DS:0d0c or DS:0d0f, in OutSession.CommandLine.
        }
        else if (session.UnknownKey(key))
        {
            // 6883: DS:16c6, in OutSession.CommandLine.
        }
        else
        {
            return;
        }

        host.Redraw();
    }

    private bool PressOutInteraction(OutSession session, char key)
    {
        if (!session.Interact(key))
        {
            return false;
        }

        host.Redraw();
        return true;
    }
}
