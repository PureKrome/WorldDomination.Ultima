namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// Decides which key-downs are the overlay key. Only the grave key's own events map to <see cref="HostKey.Oem3"/>; every other key
/// passes through even while the grave key is held (so Esc, Enter, arrows and rolled-over keys still work). Where the grave key
/// reports a code other than the tilde one (non-US layouts), the first key-down that arrives while the physical key is down is taken
/// as its event, and later key-downs with that same code (auto-repeats) follow it.
/// </summary>
public sealed class OverlayKeyMapper
{
    /// <summary>The MonoGame <c>Keys.OemTilde</c> value.</summary>
    public const int TildeKeyCode = 192;

    private int? _claimedCode;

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

        _claimedCode ??= keyCode;
        return _claimedCode == keyCode ? HostKey.Oem3 : mapped;
    }
}
