using System.Reflection;
using System.Runtime.InteropServices;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>
/// The few SDL2 calls the host makes itself, and the native-library preload that MonoGame needs in a single-file
/// publish (m2-spike.md): the natives are extracted outside the exe's folder, where only .NET's own resolver looks, so
/// they are loaded through it before any MonoGame type runs.
/// </summary>
internal static partial class SdlNative
{
    private const uint MessageBoxError = 0x10, MessageBoxInformation = 0x40;
    private static bool _resolverSet;

    /// <summary>Loads SDL2 and OpenAL into the process; call before touching any MonoGame type.</summary>
    internal static void Preload()
    {
        var assembly = typeof(SdlNative).Assembly;
        EnsureResolver();
        foreach (string name in Names(NativeLibraryNames.Sdl))
        {
            if (NativeLibrary.TryLoad(name, assembly, null, out _))
            {
                break;
            }
        }

        foreach (string name in Names(NativeLibraryNames.OpenAl))
        {
            if (NativeLibrary.TryLoad(name, assembly, null, out _))
            {
                break;
            }
        }
    }

    internal static void ShowError(IntPtr owner, string title, string message) => Show(MessageBoxError, title, message, owner);

    internal static void ShowInformation(IntPtr owner, string title, string message) => Show(MessageBoxInformation, title, message, owner);

    /// <summary>Asks SDL to keep the window at least this big (the frame and strip would otherwise be crushed).</summary>
    internal static void SetMinimumWindowSize(IntPtr window, int width, int height)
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

    private static void Show(uint flags, string title, string message, IntPtr owner)
    {
        EnsureResolver();
        try
        {
            _ = SDL_ShowSimpleMessageBox(flags, title, message, owner);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Without SDL there is no dialog; write the text where a console can see it.
            Console.Error.WriteLine($"{title}: {message}");
        }
    }

    private static IReadOnlyList<string> Names(string library) =>
        NativeLibraryNames.Candidates(library, OperatingSystem.IsWindows() ? HostOs.Windows : OperatingSystem.IsMacOS() ? HostOs.MacOs : HostOs.Linux);

    // The "SDL2" in the DllImports below is a logical name; map it to the file this OS ships.
    private static void EnsureResolver()
    {
        if (_resolverSet)
        {
            return;
        }

        _resolverSet = true;
        NativeLibrary.SetDllImportResolver(typeof(SdlNative).Assembly, Resolve);
    }

    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name == "SDL2")
        {
            foreach (string candidate in Names(NativeLibraryNames.Sdl))
            {
                if (NativeLibrary.TryLoad(candidate, assembly, path, out var handle))
                {
                    return handle;
                }
            }
        }

        return IntPtr.Zero;
    }

    [LibraryImport("SDL2", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SDL_ShowSimpleMessageBox(uint flags, string title, string message, IntPtr window);

    [LibraryImport("SDL2")]
    private static partial void SDL_SetWindowMinimumSize(IntPtr window, int width, int height);
}
