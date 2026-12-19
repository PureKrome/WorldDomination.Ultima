using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.Application;

internal static class Program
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

    private static int Main(string[] args)
    {
        try
        {
            var options = ParseOptions(args);
            string? settingsPath = SettingsLocation.Resolve(SettingsEnvironment.Current());
            var settings = new GameSettingsService(new FileSettingsStore(), settingsPath);
            if (options.Check)
            {
                var result = GameCheck.Run(settings, options.GameDirectory, DefaultGameDirectory, options.SaveDirectory, settingsPath);
                Console.Out.Write(result.ToJson() + Environment.NewLine);
                return result.ExitCode;
            }

            Console.Error.WriteLine("Ultima II is not playable yet: gameplay arrives in later milestones (U2-C onward). Use --check to verify the game files.");
            return ExitNotReady;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"{ex.Message}{Environment.NewLine}{Usage}");
            return ExitBadArguments;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(ex.Message);
            return ExitNotReady;
        }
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

    private sealed record Options(bool Check, string? GameDirectory, string SaveDirectory);
}
