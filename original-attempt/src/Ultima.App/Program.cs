using Ultima.Core.Launcher;

namespace Ultima.App;

internal static class Program
{
    private const string Usage = "Usage: Ultima.App [--game-dir <path>] [--video cga|ega|tandy] [original argument]";

    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);

        if (args is ["--help"])
        {
            MessageBox.Show(Usage, "Ultima I");
            return 0;
        }

        try
        {
            var (directory, adapter, originalArgument) = ParseOptions(args);
            var assets = LauncherAssets.Read(File.ReadAllBytes(Path.Combine(directory, "ULTIMA.EXE")));
            var session = new LauncherSession(assets, adapter, originalArgument);
            using var window = new LauncherWindow(session, directory);
            Application.Run(window);
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            MessageBox.Show($"{ex.Message}\n\n{Usage}", "Ultima I - startup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static (string Directory, VideoAdapter Adapter, string? OriginalArgument) ParseOptions(string[] args)
    {
        string? directory = null, originalArgument = null;
        VideoAdapter adapter = VideoAdapter.Ega;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--game-dir":
                    directory = ReadValue("--game-dir");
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
                        throw new ArgumentException($"Unexpected argument: {args[i]}");
                    originalArgument = args[i];
                    break;
            }

            string ReadValue(string option)
            {
                if (++i == args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException($"{option} requires a value.");
                return args[i];
            }
        }

        directory ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Steam\steamapps\common\Ultima I");
        return (directory, adapter, originalArgument);
    }
}
