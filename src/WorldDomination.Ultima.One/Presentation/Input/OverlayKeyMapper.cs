namespace WorldDomination.Ultima.One.Presentation.Input;

/// <summary>What one key-down means: the key to route and whether it is a fresh press of the overlay key.</summary>
/// <param name="Key">The key to route; <see cref="HostKey.Oem3"/> for the overlay key.</param>
/// <param name="Toggle">True when this key-down is the first sight of a press of the overlay key, so the overlay should toggle.</param>
public readonly record struct OverlayKeyResult(HostKey Key, bool Toggle);

/// <summary>
/// Decides which key-downs are the overlay key, and when a press of it toggles the overlay. Only the grave key's own events map to
/// <see cref="HostKey.Oem3"/>; every other key passes through even while the grave key is held (so Esc, Enter, arrows and rolled-over
/// keys still work). Where the grave key reports a code other than the tilde one (non-US layouts), the first key-down of a key the
/// game does not use (an unnamed or OEM key) that arrives while the physical key is down is taken as its event, and later key-downs
/// with that same code (auto-repeats) follow it. A press toggles once: whichever of the key-down event and the per-update scancode
/// poll sees it first toggles, and the other (and every auto-repeat) is ignored until the key has been seen released.
/// </summary>
public sealed class OverlayKeyMapper
{
    /// <summary>The MonoGame <c>Keys.OemTilde</c> value.</summary>
    public const int TildeKeyCode = 192;

    private int? _claimedCode;
    private bool _pressSeen;

    /// <summary>Handles one key-down: maps it and reports whether it starts a press of the overlay key.</summary>
    /// <param name="keyCode">The host's key code of this event.</param>
    /// <param name="mapped">What the event maps to when it is not the overlay key.</param>
    /// <param name="graveDown">Whether the physical grave key (SDL scancode 53) is down now.</param>
    /// <returns>The key to route, and whether the overlay should toggle for it.</returns>
    public OverlayKeyResult KeyDown(int keyCode, HostKey mapped, bool graveDown)
    {
        var key = Map(keyCode, mapped, graveDown);
        if (key != HostKey.Oem3 || _pressSeen)
        {
            return new OverlayKeyResult(key, false);
        }

        _pressSeen = true;
        return new OverlayKeyResult(key, true);
    }

    /// <summary>Handles the once-per-update sample of the physical grave key.</summary>
    /// <param name="graveDown">Whether the physical grave key is down now.</param>
    /// <returns>True when this is a press no key-down event has toggled for yet.</returns>
    public bool Poll(bool graveDown)
    {
        if (!graveDown)
        {
            _pressSeen = false;
            return false;
        }

        if (_pressSeen)
        {
            return false;
        }

        _pressSeen = true;
        return true;
    }

    /// <summary>Maps one key-down.</summary>
    /// <param name="keyCode">The host's key code of this event.</param>
    /// <param name="mapped">What the event maps to when it is not the overlay key.</param>
    /// <param name="graveDown">Whether the physical grave key (SDL scancode 53) is down now.</param>
    /// <returns><see cref="HostKey.Oem3"/> for the overlay key, otherwise <paramref name="mapped"/>.</returns>
    public HostKey Map(int keyCode, HostKey mapped, bool graveDown)
    {
        if (!graveDown)
        {
            _claimedCode = null;
            return keyCode == TildeKeyCode ? HostKey.Oem3 : mapped;
        }

        if (keyCode == TildeKeyCode)
        {
            _claimedCode = keyCode;
            return HostKey.Oem3;
        }

        // A key the game uses (Esc, Back, arrows, letters, ...) pumped in the same frame is never the grave key.
        if (_claimedCode is null && mapped is HostKey.None or >= HostKey.Oem1 and <= HostKey.Oem102)
        {
            _claimedCode = keyCode;
        }

        return _claimedCode == keyCode ? HostKey.Oem3 : mapped;
    }
}
