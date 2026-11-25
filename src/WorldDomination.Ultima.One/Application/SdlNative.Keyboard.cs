using System.Runtime.InteropServices;

namespace WorldDomination.Ultima.One.Application;

internal static partial class SdlNative
{
    /// <summary>SDL_SCANCODE_GRAVE: the physical key left of 1 on every layout (m2-spike.md, auto-decision M2-Q5).</summary>
    internal const int ScancodeGrave = 53;

    /// <summary>
    /// Reads whether a physical key is down, by SDL scancode, from the keyboard state SDL keeps. Unlike a key code it does
    /// not depend on the keyboard layout.
    /// </summary>
    /// <param name="scancode">The SDL scancode.</param>
    /// <returns>True or false, or null when SDL cannot be asked (the caller falls back to the key code).</returns>
    internal static bool? IsScancodeDown(int scancode)
    {
        EnsureResolver();
        try
        {
            IntPtr state = SDL_GetKeyboardState(out int length);
            if (state == IntPtr.Zero || (uint)scancode >= (uint)length)
            {
                return null;
            }

            return Marshal.ReadByte(state, scancode) != 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    [LibraryImport("SDL2")]
    private static partial IntPtr SDL_GetKeyboardState(out int numkeys);
}
