using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>Composition root: wires the real process, registry and file seams into the logic project and opens the main window.</summary>
internal sealed class App : Avalonia.Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var game = new UltimaOneGame(
                UltimaOneGame.LocateExecutable(AppContext.BaseDirectory, OperatingSystem.IsWindows()),
                SettingsFile.ForCurrentUser(),
                LauncherSettingsFile.ForCurrentUser(),
                new RegistryInstallSources(),
                new ProcessCommandRunner(),
                new ProcessStarter());
            var two = new UltimaTwoGame(
                UltimaTwoGame.LocateExecutable(AppContext.BaseDirectory, OperatingSystem.IsWindows()),
                SettingsFile.ForUltimaTwo(),
                LauncherSettingsFile.ForCurrentUser(),
                new RegistryInstallSources(),
                new ProcessCommandRunner(),
                new ProcessStarter());
            desktop.MainWindow = new MainWindow(game, two);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
