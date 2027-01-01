using Microsoft.Xna.Framework.Input;

namespace WorldDomination.Ultima.One.PresentationTests.Input.MonoGameKeyMapTests;

internal static class MonoGameKeyMapFixture
{
    public static TheoryData<Keys, HostKey> Named => new()
    {
        { Keys.Back, HostKey.Back }, { Keys.Tab, HostKey.Tab }, { Keys.Enter, HostKey.Enter },
        { Keys.CapsLock, HostKey.CapsLock }, { Keys.Escape, HostKey.Escape }, { Keys.Space, HostKey.Space },
        { Keys.PageUp, HostKey.PageUp }, { Keys.PageDown, HostKey.PageDown }, { Keys.End, HostKey.End },
        { Keys.Home, HostKey.Home }, { Keys.Left, HostKey.Left }, { Keys.Up, HostKey.Up },
        { Keys.Right, HostKey.Right }, { Keys.Down, HostKey.Down }, { Keys.Insert, HostKey.Insert },
        { Keys.Delete, HostKey.Delete }, { Keys.LeftWindows, HostKey.LWin }, { Keys.RightWindows, HostKey.RWin },
        { Keys.Multiply, HostKey.Multiply }, { Keys.Add, HostKey.Add }, { Keys.Subtract, HostKey.Subtract },
        { Keys.Decimal, HostKey.Decimal }, { Keys.Divide, HostKey.Divide }, { Keys.NumLock, HostKey.NumLock },
        { Keys.Scroll, HostKey.Scroll }, { Keys.OemSemicolon, HostKey.Oem1 }, { Keys.OemBackslash, HostKey.Oem102 },
        { Keys.LeftShift, HostKey.ShiftKey }, { Keys.RightShift, HostKey.ShiftKey },
        { Keys.LeftControl, HostKey.ControlKey }, { Keys.RightControl, HostKey.ControlKey },
        { Keys.LeftAlt, HostKey.Menu }, { Keys.RightAlt, HostKey.Menu }, { Keys.None, HostKey.None }
    };
}
