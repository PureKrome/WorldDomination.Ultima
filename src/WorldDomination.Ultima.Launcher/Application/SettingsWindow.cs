using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// The settings dialog for Ultima I: a folder picker for the original game and a file picker for the port program, no typed paths.
/// Closes with true when the choices were saved.
/// </summary>
internal sealed class SettingsWindow : Window
{
    private readonly UltimaOneGame _game;
    private readonly TextBlock _folder = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly TextBlock _port = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly TextBlock _error = new() { Foreground = Avalonia.Media.Brushes.OrangeRed, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly Button _save = new() { Content = "Save", IsDefault = true };
    private string? _selected;
    private string? _selectedPort;

    public SettingsWindow(UltimaOneGame game, string title)
    {
        _game = game;
        _folder.Text = "Loading...";
        _port.Text = "Loading...";
        _save.IsEnabled = false;
        Title = $"Settings - {title}";
        Icon = LauncherIcon.Window;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        // Reading the settings files can block, so it is done off the UI thread after the window opens.
        Opened += async (_, _) =>
        {
            (_selected, _selectedPort) = await Task.Run(() =>
            {
                // A stored path that is not a full path is unusable, so the dialog shows the default for it.
                var port = _game.ResolvePort();
                return (_game.ChosenFolder, port.Source == PortSource.Chosen ? port.Path : null);
            });
            ShowCurrent();
            _save.IsEnabled = true;
        };

        var choose = new Button { Content = "Choose game folder..." };
        choose.Click += async (_, _) => await ChooseAsync();
        var automatic = new Button { Content = "Use automatic detection" };
        automatic.Click += (_, _) =>
        {
            _selected = null;
            ShowCurrent();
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

        var pick = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        pick.Children.AddRange([choose, automatic]);
        var pickPort = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        pickPort.Children.AddRange([choosePort, defaultPort]);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.AddRange([_save, cancel]);

        var content = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        content.Children.Add(new TextBlock { Text = "Game folder", FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(_folder);
        content.Children.Add(pick);
        content.Children.Add(new TextBlock { Text = "Port program", FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(_port);
        content.Children.Add(pickPort);
        content.Children.Add(_error);
        content.Children.Add(buttons);
        Content = content;
    }

    private void ShowCurrent()
    {
        _folder.Text = _selected ?? "Automatic (Steam, then GOG)";
        _port.Text = _selectedPort ?? "Default (beside the launcher)";
    }

    private async Task ChooseAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choose the Ultima I game folder",
            AllowMultiple = false
        });
        string? path = folders.Count == 1 ? folders[0].TryGetLocalPath() : null;
        if (path is not null)
        {
            _selected = path;
            ShowCurrent();
        }
    }

    private async Task ChoosePortAsync()
    {
        var options = new FilePickerOpenOptions { Title = "Choose the Ultima I port program", AllowMultiple = false };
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
        string? selected = _selected;
        string? selectedPort = _selectedPort;
        var result = await Task.Run(() => _game.Save(selected, selectedPort));
        switch (result)
        {
            case SaveResult.Failed failed:
                _error.Text = failed.Reason;
                _save.IsEnabled = true;
                break;
            default:
                Close(true);
                break;
        }
    }
}
