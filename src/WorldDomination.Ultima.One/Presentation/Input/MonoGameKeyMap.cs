namespace WorldDomination.Ultima.One.Presentation.Input;

/// <summary>
/// Translates a MonoGame <c>Keys</c> value (passed as its integer) to a <see cref="HostKey"/>. MonoGame numbers most keys
/// as the Win32 virtual-key codes, so those pass through; the left and right modifier keys, which MonoGame names
/// separately, fold onto the generic Shift, Control and Alt keys that the Win32 key events of the WinForms host carried.
/// Taking the integer keeps Presentation free of any MonoGame reference.
/// </summary>
public static class MonoGameKeyMap
{
    private const int LeftShift = 160, RightShift = 161, LeftControl = 162, RightControl = 163, LeftAlt = 164, RightAlt = 165;

    /// <summary>Maps a key.</summary>
    /// <param name="keyCode">The MonoGame <c>Keys</c> value.</param>
    /// <returns>The host key, or <see cref="HostKey.None"/> for a key the game never reads.</returns>
    public static HostKey ToHostKey(int keyCode) => keyCode switch
    {
        LeftShift or RightShift => HostKey.ShiftKey,
        LeftControl or RightControl => HostKey.ControlKey,
        LeftAlt or RightAlt => HostKey.Menu,
        _ => Enum.IsDefined((HostKey)keyCode) || keyCode is >= (int)HostKey.Oem1 and <= (int)HostKey.Oem102
            ? (HostKey)keyCode
            : HostKey.None
    };
}
