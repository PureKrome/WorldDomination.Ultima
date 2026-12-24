using System.Runtime.InteropServices;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.Application;

/// <summary>The native-library preload that MonoGame needs in a single-file publish (<see cref="NativeLibraryNames"/>).</summary>
internal static class NativeLibraries
{
    /// <summary>Loads SDL2 and OpenAL into the process; call before creating any MonoGame object. A library that cannot be loaded is left for MonoGame to report.</summary>
    internal static void Preload()
    {
        var os = OperatingSystem.IsWindows() ? HostOs.Windows : OperatingSystem.IsMacOS() ? HostOs.MacOs : HostOs.Linux;
        foreach (string library in (string[])[NativeLibraryNames.Sdl, NativeLibraryNames.OpenAl])
        {
            foreach (string name in NativeLibraryNames.Candidates(library, os))
            {
                if (NativeLibrary.TryLoad(name, typeof(NativeLibraries).Assembly, null, out _))
                {
                    break;
                }
            }
        }
    }
}
