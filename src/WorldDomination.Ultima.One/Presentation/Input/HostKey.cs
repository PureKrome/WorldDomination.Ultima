namespace WorldDomination.Ultima.One.Presentation.Input;

/// <summary>
/// A physical key as a host reports it. The values are the Win32 virtual-key codes, so a host can cast its key
/// code and another host maps its own enum onto these names. Only the keys the game reads are named.
/// </summary>
public enum HostKey
{
    /// <summary>No key, or a key the game never reads.</summary>
    None = 0,
    Back = 0x08,
    Tab = 0x09,
    Enter = 0x0d,
    ShiftKey = 0x10,
    ControlKey = 0x11,
    Menu = 0x12,
    CapsLock = 0x14,
    Escape = 0x1b,
    Space = 0x20,
    PageUp = 0x21,
    PageDown = 0x22,
    End = 0x23,
    Home = 0x24,
    Left = 0x25,
    Up = 0x26,
    Right = 0x27,
    Down = 0x28,
    Insert = 0x2d,
    Delete = 0x2e,
    D0 = 0x30,
    D1,
    D2,
    D3,
    D4,
    D5,
    D6,
    D7,
    D8,
    D9,
    A = 0x41,
    B,
    C,
    D,
    E,
    F,
    G,
    H,
    I,
    J,
    K,
    L,
    M,
    N,
    O,
    P,
    Q,
    R,
    S,
    T,
    U,
    V,
    W,
    X,
    Y,
    Z,
    LWin = 0x5b,
    RWin = 0x5c,
    NumPad0 = 0x60,
    NumPad1,
    NumPad2,
    NumPad3,
    NumPad4,
    NumPad5,
    NumPad6,
    NumPad7,
    NumPad8,
    NumPad9,
    Multiply = 0x6a,
    Add = 0x6b,
    Subtract = 0x6d,
    Decimal = 0x6e,
    Divide = 0x6f,
    F1 = 0x70,
    F2,
    F3,
    F4,
    F5,
    F6,
    F7,
    F8,
    F9,
    F10,
    F11,
    F12,
    NumLock = 0x90,
    Scroll = 0x91,
    Oem1 = 0xba,

    /// <summary>The key left of 1 on a US keyboard (VK_OEM_3, the tilde key): the overlay key. A host also reports the physical key as this one on layouts that give it another meaning.</summary>
    Oem3 = 0xc0,
    Oem102 = 0xe2
}

/// <summary>The modifier keys held with a key.</summary>
[Flags]
public enum HostModifiers
{
    /// <summary>No modifier.</summary>
    None = 0,

    /// <summary>Shift is held.</summary>
    Shift = 1,

    /// <summary>Control is held.</summary>
    Control = 2,

    /// <summary>Alt is held.</summary>
    Alt = 4
}

/// <summary>One key-down, with the modifiers held at the time.</summary>
public readonly record struct HostKeyEvent(HostKey Key, HostModifiers Modifiers = HostModifiers.None)
{
    /// <summary>The key when no modifier is held, otherwise <see cref="HostKey.None"/> (an exact match in a key table).</summary>
    internal HostKey Bare => Modifiers == HostModifiers.None ? Key : HostKey.None;

    internal bool HasAltOrControl => (Modifiers & (HostModifiers.Alt | HostModifiers.Control)) != 0;
}
