using System.Reflection;
using System.Runtime.InteropServices;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.Application;

/// <summary>The one SDL2 call the window makes itself: keeping the window from being dragged smaller than the frame can use.</summary>
internal static partial class SdlWindow
{
    private static bool _resolverSet;

    /// <summary>Asks SDL to keep the window at least this big; a nicety, so a missing library or entry point is ignored.</summary>
    /// <param name="window">The SDL window handle (MonoGame's <c>Window.Handle</c>).</param>
    /// <param name="width">The smallest client width.</param>
    /// <param name="height">The smallest client height.</param>
    internal static void SetMinimumSize(IntPtr window, int width, int height)
    {
        EnsureResolver();
        try
        {
            SDL_SetWindowMinimumSize(window, width, height);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // The minimum size is a nicety.
        }
    }

    // The "SDL2" in the DllImport below is a logical name; map it to the file this OS ships.
    private static void EnsureResolver()
    {
        if (_resolverSet)
        {
            return;
        }

        _resolverSet = true;
        NativeLibrary.SetDllImportResolver(typeof(SdlWindow).Assembly, Resolve);
    }

    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name == "SDL2")
        {
            var os = OperatingSystem.IsWindows() ? HostOs.Windows : OperatingSystem.IsMacOS() ? HostOs.MacOs : HostOs.Linux;
            foreach (string candidate in NativeLibraryNames.Candidates(NativeLibraryNames.Sdl, os))
            {
                if (NativeLibrary.TryLoad(candidate, assembly, path, out var handle))
                {
                    return handle;
                }
            }
        }

        return IntPtr.Zero;
    }

    [LibraryImport("SDL2")]
    private static partial void SDL_SetWindowMinimumSize(IntPtr window, int width, int height);
}
