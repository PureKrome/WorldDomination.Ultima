using Avalonia;

namespace WorldDomination.Ultima.Launcher.Application;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args) =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
}
