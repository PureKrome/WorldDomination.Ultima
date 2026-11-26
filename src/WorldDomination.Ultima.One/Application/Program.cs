using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

internal static partial class Program
{
    private const string Usage = """
        Usage: WorldDomination.Ultima.One.Application [--game-dir <path>] [--save-dir <path>] [--video cga|ega|tandy] [original argument]
               WorldDomination.Ultima.One.Application --check [--game-dir <path>] [--save-dir <path>]

        --check prints one JSON object describing whether the game can start, then exits (0 ready, 1 not ready, 2 bad arguments). It opens no window.

        --game-dir is for assets only and applies to this run. Without it the game folder in settings.json is used, then the Steam default for this OS.
        Saves default to the per-user local data folder, under WorldDomination.Ultima/One/Saves.
        File names in the game folder are matched ignoring letter case.
        The save path must be writable and local, outside the game install, without symlink or junction traversal. There is no fallback.
        """;

    private static int Main(string[] args)
    {
        if (args.Contains("--check"))
        {
            return RunCheck(args);
        }

        SdlNative.Preload();

        if (args is ["--help"])
        {
            new SdlHostDialogs().ShowInformation(WindowTitle.AppName, Usage);
            return 0;
        }

        try
        {
            var (commandLineDirectory, saveDirectory, adapter, originalArgument) = ParseOptions(args);
            string? settingsPath = SettingsLocation.Resolve(SettingsEnvironment.Current());
            var settings = new GameSettingsService(new FileSettingsStore(), settingsPath);
            string directory = settings.ResolveGameDirectory(
                commandLineDirectory,
                DefaultGameDirectory).Directory;
            ProofOfPurchase.Require(directory);
            var files = GameFileInspection.Inspect(directory);
            if (!files.IsOk)
            {
                new SdlHostDialogs().ShowError($"{WindowTitle.AppName} - startup error", files.ToMessage());
                return 1;
            }

            var storage = new PlayerSlotStorage(saveDirectory, directory);
            // --video wins for this run; otherwise the video option saved by the launcher or the overlay applies (U1-14).
            var commandLine = args.Contains("--video")
                ? new Dictionary<string, OptionValue> { [OverlaySetup.VideoId] = new OptionValue.Text(adapter.ToString().ToLowerInvariant()) }
                : null;
            var setup = OverlaySetup.Load(AppContext.BaseDirectory, settingsPath, commandLine);
            var session = new LauncherSession(setup.Video() ?? adapter, originalArgument);
            return RunGame(session, directory, storage, setup);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            new SdlHostDialogs().ShowError($"{WindowTitle.AppName} - startup error", $"{ex.Message}\n\n{Usage}");
            return 1;
        }
    }

    // Kept out of Main so --check never loads MonoGame.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunGame(LauncherSession session, string directory, PlayerSlotStorage storage, OverlaySetup setup)
    {
        using var game = new UltimaGame(session, directory, storage, setup);
        game.Run();
        return 0;
    }

    private static int RunCheck(string[] args)
    {
        // This is a WinExe on Windows: attach to the parent console so output works when started from a console. A redirected pipe or file is inherited as is.
        const uint AttachParentProcess = 0xFFFFFFFF;
        if (OperatingSystem.IsWindows())
        {
            AttachConsole(AttachParentProcess);
        }

        try
        {
            var (commandLineDirectory, saveDirectory, _, originalArgument) = ParseOptions(args.Where(arg => arg != "--check").ToArray());
            if (args.Contains("--video") || originalArgument is not null)
            {
                throw new ArgumentException("--check cannot be combined with --video or an original argument.");
            }

            string? settingsPath = SettingsLocation.Resolve(SettingsEnvironment.Current());
            var settings = new GameSettingsService(new FileSettingsStore(), settingsPath);
            var result = GameCheck.Run(
                settings,
                commandLineDirectory,
                DefaultGameDirectory,
                saveDirectory,
                settingsPath);
            WriteStandardOutput(result.ToJson() + Environment.NewLine);
            return result.ExitCode;
        }
        catch (ArgumentException ex)
        {
            WriteStandardError($"{ex.Message}{Environment.NewLine}{Usage}{Environment.NewLine}");
            return 2;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            WriteStandardError(ex.Message + Environment.NewLine);
            return 1;
        }
    }

    private static string DefaultGameDirectory() =>
        SteamDefaults.Resolve(GameFolderEnvironment.Current(), Directory.Exists)
        ?? throw new IOException("The OS did not provide a home folder for the default Steam location. Specify --game-dir.");

    private static void WriteStandardOutput(string text) => Write(OrConsole(Console.OpenStandardOutput()), text);

    private static void WriteStandardError(string text) => Write(OrConsole(Console.OpenStandardError()), text);

    // A WinExe started from a console without a redirect has no standard handles, even after AttachConsole, so .NET hands back
    // Stream.Null. Write straight to the attached console instead; with no console at all the text is dropped.
    private static Stream OrConsole(Stream stream)
    {
        if (stream != Stream.Null)
        {
            return stream;
        }

        try
        {
            return !OperatingSystem.IsWindows() ? Stream.Null : new FileStream(@"\\.\CONOUT$", FileMode.Open, FileAccess.Write);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Stream.Null;
        }
    }

    private static void Write(Stream stream, string text)
    {
        using (stream)
        {
            stream.Write(new System.Text.UTF8Encoding(false).GetBytes(text));
            stream.Flush();
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint processId);

    private static (string? Directory, string SaveDirectory, VideoAdapter Adapter, string? OriginalArgument) ParseOptions(string[] args)
    {
        string? directory = null, saveDirectory = null, originalArgument = null;
        VideoAdapter adapter = VideoAdapter.Ega;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--game-dir":
                    directory = ReadValue("--game-dir");
                    break;
                case "--save-dir":
                    saveDirectory = ReadValue("--save-dir");
                    break;
                case "--video":
                    adapter = ReadValue("--video").ToLowerInvariant() switch
                    {
                        "ega" => VideoAdapter.Ega,
                        "cga" => VideoAdapter.Cga,
                        "tandy" => VideoAdapter.Tandy,
                        _ => throw new ArgumentException("--video expects 'ega', 'cga' or 'tandy'.")
                    };
                    break;
                default:
                    if (args[i].StartsWith('-') || originalArgument is not null)
                    {
                        throw new ArgumentException($"Unexpected argument: {args[i]}");
                    }

                    originalArgument = args[i];
                    break;
            }

            string ReadValue(string option)
            {
                if (++i == args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal))
                {
                    throw new ArgumentException($"{option} requires a value.");
                }

                return args[i];
            }
        }

        if (saveDirectory is null)
        {
            string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!Path.IsPathFullyQualified(localData))
            {
                throw new IOException("The OS did not provide a per-user local application data directory. Specify --save-dir.");
            }

            saveDirectory = Path.Combine(localData, "WorldDomination.Ultima", "One", "Saves");
        }
        return (directory, Path.GetFullPath(saveDirectory), adapter, originalArgument);
    }
}
