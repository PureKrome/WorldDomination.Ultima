namespace WorldDomination.Ultima.One.Presentation.Hosting;

/// <summary>The operating systems the game is published for.</summary>
public enum HostOs
{
    /// <summary>Windows (win-x64).</summary>
    Windows,

    /// <summary>Linux (linux-x64).</summary>
    Linux,

    /// <summary>macOS (osx-arm64 and osx-x64).</summary>
    MacOs
}

/// <summary>
/// The file names of the SDL2 and OpenAL natives per OS, in the order to try them. They are the names MonoGame's
/// loader asks for and the files its native packages ship (m2-spike.md); the single-file bundle extracts them and
/// only .NET's own resolver can find them there, so the host loads them by these names before MonoGame starts.
/// </summary>
public static class NativeLibraryNames
{
    /// <summary>The logical SDL2 name used by the host's own P/Invokes.</summary>
    public const string Sdl = "SDL2";

    /// <summary>The logical OpenAL name.</summary>
    public const string OpenAl = "openal";

    /// <summary>Gets the file names to try, best first, for a logical library name on an OS.</summary>
    /// <param name="library"><see cref="Sdl"/> or <see cref="OpenAl"/>.</param>
    /// <param name="os">The operating system.</param>
    /// <returns>The candidate file names.</returns>
    public static IReadOnlyList<string> Candidates(string library, HostOs os) =>
        (library, os) switch
        {
            (Sdl, HostOs.Windows) => ["SDL2.dll"],
            (Sdl, HostOs.MacOs) => ["libSDL2-2.0.0.dylib", "libSDL2.dylib"],
            (Sdl, HostOs.Linux) => ["libSDL2-2.0.so.0", "libSDL2.so"],
            (OpenAl, HostOs.Windows) => ["openal.dll", "soft_oal.dll"],
            (OpenAl, HostOs.MacOs) => ["libopenal.dylib", "libopenal.1.dylib"],
            (OpenAl, HostOs.Linux) => ["libopenal.so", "libopenal.so.1"],
            _ => throw new ArgumentOutOfRangeException(nameof(library), library, "Unknown native library.")
        };
}
