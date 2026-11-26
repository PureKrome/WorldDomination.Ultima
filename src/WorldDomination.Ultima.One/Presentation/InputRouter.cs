using System.Text;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// Routes host key and text events to the running program (launcher, GEN, OUT, SPACE or MONDAIN) the way the DOS
/// keyboard reads reach each one. It holds the input state DOS keeps in the BIOS keyboard buffer and the program
/// prompts; the host only translates its own events into <see cref="HostKeyEvent"/> and characters.
/// </summary>
public sealed partial class InputRouter(IInputHost host)
{
    private static readonly Encoding DosEncoding = CodePagesEncodingProvider.Instance.GetEncoding(
        437, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
        ?? throw new InvalidOperationException("Code page 437 is unavailable.");

    /// <summary>Handles a key-down. Returns false when the host should leave the key to its default handling.</summary>
    public bool PressKey(HostKeyEvent key)
    {
        if (key.Key == HostKey.F4 && key.Modifiers == HostModifiers.Alt)
        {
            return false;
        }

        // The overlay sits in front of every mode: while it is open it takes every key, and its own key never reaches
        // OUT's unknown-command handler or any other program's key table (U1-11).
        if (Overlay is { IsOpen: true } open)
        {
            return open.PressKey(key);
        }

        if (Overlay is not null && key.Key == HostKey.Oem3 && !OverlayKeyIsText)
        {
            return true;
        }

        // F11 and F12 hide or show the side panel's map and quest log; DOS ignores both keys, so no program misses them.
        if (Panel is not null && Panel.PressKey(key))
        {
            host.Redraw();
            return true;
        }

        if (host.Out is { } outSession)
        {
            if (outSession.PendingSpaceDeparture is not null)
            {
                QueueSpaceKey(key);
                return true;
            }

            if (outSession.PendingMondainDeparture is not null)
            {
                PressMondainKey(key);
                return true;
            }

            if (key.HasAltOrControl)
            {
                return false;
            }

            return PressOutKey(outSession, key);
        }

        if (host.Gen is null)
        {
            if (ToDosKey(key) is { IsAccepted: true } dosKey)
            {
                if (host.Launcher.Phase == LauncherPhase.Loading)
                {
                    host.SkipLoading();
                }
                else
                {
                    host.Launcher.PressKey(dosKey);
                }
            }

            return true;
        }

        if (ToGenControl(key) is { } control)
        {
            PressGenKey(control);
            return true;
        }

        return false;
    }

    /// <summary>Gets or sets the in-game overlay, or null when the host has none (the key then reaches the programs as it always did).</summary>
    public GameOverlay? Overlay { get; set; }

    /// <summary>Gets or sets the side panel whose parts F11 and F12 hide or show, or null when the host has none.</summary>
    public SidePanel? Panel { get; set; }

    /// <summary>
    /// Gets whether the overlay key is typed text rather than the overlay key right now: only GEN's character name entry
    /// (<c>0c2c</c>, up to 14 printable bytes, so <c>`</c> and <c>~</c> are legal characters) takes it. SPACE, MONDAIN, OUT and the
    /// launcher never read free text, so the overlay opens in all of them (auto-decisions.md, "#161: overlay in SPACE and MONDAIN").
    /// </summary>
    public bool OverlayKeyIsText =>
        host.Out is null && host.Gen is { Screen: GenScreen.Creation } gen && gen.Creation.Step == GenCreationStep.Name;

    /// <summary>
    /// Toggles the overlay for one press of the overlay key. The host calls it once per press (edge-detected, so a held key does
    /// not flicker it) before any key reaches a program. Returns false, and does nothing, when the key is text (see
    /// <see cref="OverlayKeyIsText"/>) or the host has no overlay; the key then types its character.
    /// </summary>
    /// <returns>True when the overlay opened or closed.</returns>
    public bool PressOverlayKey()
    {
        if (Overlay is not { } overlay)
        {
            return false;
        }

        if (overlay.IsOpen)
        {
            overlay.Close();
            return true;
        }

        if (OverlayKeyIsText)
        {
            return false;
        }

        overlay.Open();
        return true;
    }

    /// <summary>Handles a typed character. Returns true when it was consumed.</summary>
    public bool PressText(char character, HostModifiers modifiers)
    {
        if (Overlay is { IsOpen: true })
        {
            return true;
        }

        if (host.Out?.PendingSpaceDeparture is not null || host.Out?.PendingMondainDeparture is not null)
        {
            return true;
        }

        if (host.Gen is null
            || (host.Out is not null && (modifiers & (HostModifiers.Alt | HostModifiers.Control)) != 0))
        {
            return false;
        }

        if (char.IsControl(character) || char.IsSurrogate(character))
        {
            return true;
        }

        Span<char> text = [character];
        Span<byte> bytes = stackalloc byte[1];
        try
        {
            if (DosEncoding.GetBytes(text, bytes) == 1)
            {
                if (host.Out is { } session)
                {
                    PressOutText(session, (char)bytes[0]);
                }
                else
                {
                    PressGenKey((char)bytes[0]);
                }
            }
        }
        catch (EncoderFallbackException)
        {
            // There is no DOS key byte for this character.
        }

        return true;
    }

    // Maps a key-down to the INT 21h AH=07 pair DOS would deliver; a lone modifier delivers nothing.
    internal static DosKey? ToDosKey(HostKeyEvent e)
    {
        HostKey key = e.Key;
        bool alt = (e.Modifiers & HostModifiers.Alt) != 0, control = (e.Modifiers & HostModifiers.Control) != 0;
        bool shift = (e.Modifiers & HostModifiers.Shift) != 0;
        const byte otherExtended = 0xff; // Any scan code DOS poll_key ignores.
        if (key is HostKey.ShiftKey or HostKey.ControlKey or HostKey.Menu or HostKey.LWin or HostKey.RWin
            or HostKey.CapsLock or HostKey.NumLock or HostKey.Scroll or HostKey.None)
        {
            return null;
        }

        byte? scan = key switch
        {
            HostKey.Left => DosKey.ScanLeft,
            HostKey.Right => DosKey.ScanRight,
            HostKey.Up => DosKey.ScanUp,
            HostKey.Down => DosKey.ScanDown,
            >= HostKey.F1 and <= HostKey.F10 => (byte)(DosKey.ScanF1 + (key - HostKey.F1)),
            HostKey.Home or HostKey.End or HostKey.PageUp or HostKey.PageDown or HostKey.Insert or HostKey.Delete
                or HostKey.F11 or HostKey.F12 => otherExtended,
            _ => null
        };
        if (scan is { } extended)
        {
            // Shift, Ctrl or Alt change the F-key and arrow scan codes to values DOS ignores.
            return new DosKey(0, alt || control || shift && key >= HostKey.F1 ? otherExtended : extended);
        }

        // Alt+key is an extended code in DOS; everything else here produces an ASCII character.
        return alt ? new DosKey(0, otherExtended) : new DosKey(1);
    }

    internal static char? ToGenControl(HostKeyEvent e) => e.Bare switch
    {
        HostKey.Left => GenCreation.Left,
        HostKey.Right => GenCreation.Right,
        HostKey.Up => GenCreation.Up,
        HostKey.Down => GenCreation.Down,
        HostKey.Enter => '\r',
        HostKey.Escape => '\u001b',
        HostKey.Back => '\b',
        _ => null
    };

    private static OutDirection? ToOutDirection(HostKey key) => key switch
    {
        HostKey.Left => OutDirection.West,
        HostKey.Right => OutDirection.East,
        HostKey.Up => OutDirection.North,
        HostKey.Down => OutDirection.South,
        _ => null
    };

    // Only the unshifted 4, 6, 8 and 2 (top row or keypad) are attack aliases.
    private static OutDirection? ToAttackShortcut(HostKey key) => key switch
    {
        HostKey.D4 or HostKey.NumPad4 => OutDirection.West,
        HostKey.D6 or HostKey.NumPad6 => OutDirection.East,
        HostKey.D8 or HostKey.NumPad8 => OutDirection.North,
        HostKey.D2 or HostKey.NumPad2 => OutDirection.South,
        _ => null
    };
}
