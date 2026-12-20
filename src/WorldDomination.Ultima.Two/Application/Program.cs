using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.Application;

internal static partial class Program
{
    private const string Usage = """
        Usage: WorldDomination.Ultima.Two.Application [--game-dir <path>] [--save-dir <path>]
               WorldDomination.Ultima.Two.Application --check [--game-dir <path>] [--save-dir <path>]

        --check prints one JSON object describing whether the game can start, then exits (0 ready, 1 not ready, 2 bad arguments). It opens no window.

        --game-dir is for assets only and applies to this run. Without it the game folder in settings.json is used, then the Steam default for this OS.
        Saves default to the per-user local data folder, under WorldDomination.Ultima/Two/Saves. The game folder is never written to.
        File names in the game folder are matched ignoring letter case.
        """;

    private const int ExitReady = 0;
    private const int ExitNotReady = 1;
    private const int ExitBadArguments = 2;
    private const uint AttachParentProcess = 0xFFFFFFFF;

    private static int Main(string[] args)
    {
        // This is a WinExe on Windows: attach to the parent console so output works when started from a console. A redirected pipe or file is inherited as is.
        if (OperatingSystem.IsWindows())
        {
            AttachConsole(AttachParentProcess);
        }

        try
        {
            var options = ParseOptions(args);
            string? settingsPath = SettingsLocation.Resolve(SettingsEnvironment.Current());
            var settings = new GameSettingsService(new FileSettingsStore(), settingsPath);
            if (options.Check)
            {
                var result = GameCheck.Run(settings, options.GameDirectory, DefaultGameDirectory, options.SaveDirectory, settingsPath);
                Write(Console.OpenStandardOutput(), result.ToJson() + Environment.NewLine);
                return result.ExitCode;
            }

            return Run(options, settings, settingsPath);
        }
        catch (ArgumentException ex)
        {
            Write(Console.OpenStandardError(), $"{ex.Message}{Environment.NewLine}{Usage}{Environment.NewLine}");
            return ExitBadArguments;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Write(Console.OpenStandardError(), ex.Message + Environment.NewLine);
            return ExitNotReady;
        }
    }

    // Kept out of Main so --check never loads MonoGame.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(Options options, GameSettingsService settings, string? settingsPath)
    {
        var resolved = settings.ResolveGameDirectory(options.GameDirectory, DefaultGameDirectory);
        var start = GameStart.Create(resolved.Directory, options.SaveDirectory, settings, settingsPath);
        using var game = new UltimaTwoGame(start);
        game.Run();
        return start.Session.IsUnavailable ? ExitNotReady : ExitReady;
    }

    private static string DefaultGameDirectory() =>
        SteamDefaults.Resolve(GameFolderEnvironment.Current(), Directory.Exists)
        ?? throw new IOException("The OS did not provide a home folder for the default Steam location. Specify --game-dir.");

    private static Options ParseOptions(string[] args)
    {
        bool check = false;
        string? gameDirectory = null, saveDirectory = null;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--check":
                    check = true;
                    break;
                case "--game-dir":
                    gameDirectory = ReadValue(args, ref i, "--game-dir");
                    break;
                case "--save-dir":
                    saveDirectory = ReadValue(args, ref i, "--save-dir");
                    break;
                default:
                    throw new ArgumentException($"Unexpected argument: {args[i]}");
            }
        }

        return new Options(check, gameDirectory, Path.GetFullPath(saveDirectory ?? DefaultSaveDirectory()));
    }

    private static string ReadValue(string[] args, ref int i, string option)
    {
        if (++i == args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ArgumentException($"{option} requires a value.");
        }

        return args[i];
    }

    private static string DefaultSaveDirectory()
    {
        string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.IsPathFullyQualified(localData)
            ? Path.Combine(localData, "WorldDomination.Ultima", "Two", "Saves")
            : throw new IOException("The OS did not provide a per-user local application data directory. Specify --save-dir.");
    }

    // A WinExe started from a console without a redirect has no standard handles, even after AttachConsole, so .NET hands back Stream.Null.
    // Write straight to the attached console instead; with no console at all the text is dropped.
    private static void Write(Stream stream, string text)
    {
        Stream target = stream;
        if (stream == Stream.Null && OperatingSystem.IsWindows())
        {
            try
            {
                target = new FileStream(@"\\.\CONOUT$", FileMode.Open, FileAccess.Write);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return;
            }
        }

        using (target)
        {
            target.Write(System.Text.Encoding.UTF8.GetBytes(text));
            target.Flush();
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint processId);

    private sealed record Options(bool Check, string? GameDirectory, string SaveDirectory);
}
