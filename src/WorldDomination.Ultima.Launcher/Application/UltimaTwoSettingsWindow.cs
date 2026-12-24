using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// The settings dialog for Ultima II: a file picker for the port program, no typed paths. The game folder is not here: the port reads its own
/// <c>settings.json</c> and the Steam default. Closes with true when the choice was saved.
/// </summary>
internal sealed class UltimaTwoSettingsWindow : Window
{
    private readonly UltimaTwoGame _game;
    private readonly TextBlock _port = new() { Text = "Loading...", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _error = new() { Foreground = Brushes.OrangeRed, TextWrapping = TextWrapping.Wrap };
    private readonly Button _save = new() { Content = "Save", IsDefault = true, IsEnabled = false };
    private string? _selectedPort;

    public UltimaTwoSettingsWindow(UltimaTwoGame game, string title)
    {
        _game = game;
        Title = $"Settings - {title}";
        Icon = LauncherIcon.Window;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        // Reading the settings file can block, so it is done off the UI thread after the window opens.
        Opened += async (_, _) =>
        {
            // A stored path that is not a full path is unusable, so the dialog shows the default for it.
            _selectedPort = await Task.Run(() => _game.ResolvePort() is { Source: PortSource.Chosen } port ? port.Path : null);
            ShowCurrent();
            _save.IsEnabled = true;
        };

        var choosePort = new Button { Content = "Choose port program..." };
        choosePort.Click += async (_, _) => await ChoosePortAsync();
        var defaultPort = new Button { Content = "Use the default" };
        defaultPort.Click += (_, _) =>
        {
            _selectedPort = null;
            ShowCurrent();
        };
        _save.Click += async (_, _) => await SaveAsync();
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (_, _) => Close(false);

        var pickPort = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        pickPort.Children.AddRange([choosePort, defaultPort]);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.AddRange([_save, cancel]);

        var content = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        content.Children.Add(new TextBlock { Text = "Port program", FontWeight = FontWeight.Bold });
        content.Children.Add(_port);
        content.Children.Add(pickPort);
        content.Children.Add(_error);
        content.Children.Add(buttons);
        Content = content;
    }

    private void ShowCurrent() => _port.Text = _selectedPort ?? "Default (beside the launcher)";

    private async Task ChoosePortAsync()
    {
        var options = new FilePickerOpenOptions { Title = "Choose the Ultima II port program", AllowMultiple = false };
        if (OperatingSystem.IsWindows())
        {
            options.FileTypeFilter = [new FilePickerFileType("Programs") { Patterns = ["*.exe"] }];
        }

        var files = await StorageProvider.OpenFilePickerAsync(options);
        string? path = files.Count == 1 ? files[0].TryGetLocalPath() : null;
        if (path is not null)
        {
            _selectedPort = path;
            ShowCurrent();
        }
    }

    private async Task SaveAsync()
    {
        _save.IsEnabled = false;
        _error.Text = string.Empty;
        string? selectedPort = _selectedPort;
        var result = await Task.Run(() => _game.Save(selectedPort));
        if (result is SaveResult.Failed failed)
        {
            _error.Text = failed.Reason;
            _save.IsEnabled = true;
        }
        else
        {
            Close(true);
        }
    }
}
