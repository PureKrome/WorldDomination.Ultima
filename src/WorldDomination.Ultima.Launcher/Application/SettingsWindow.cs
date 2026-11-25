using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>The settings dialog for Ultima I: a folder picker only, no typed path. Closes with true when the choice was saved.</summary>
internal sealed class SettingsWindow : Window
{
    private readonly UltimaOneGame _game;
    private readonly TextBlock _folder = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly TextBlock _error = new() { Foreground = Avalonia.Media.Brushes.OrangeRed, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private readonly Button _save = new() { Content = "Save", IsDefault = true };
    private string? _selected;

    public SettingsWindow(UltimaOneGame game, string title)
    {
        _game = game;
        _folder.Text = "Loading...";
        _save.IsEnabled = false;
        Title = $"Settings - {title}";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        // Reading the settings file can block, so it is done off the UI thread after the window opens.
        Opened += async (_, _) =>
        {
            _selected = await Task.Run(() => _game.ChosenFolder);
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
        _save.Click += async (_, _) => await SaveAsync();
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (_, _) => Close(false);

        var pick = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        pick.Children.AddRange([choose, automatic]);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.AddRange([_save, cancel]);

        var content = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        content.Children.Add(new TextBlock { Text = "Game folder", FontWeight = Avalonia.Media.FontWeight.Bold });
        content.Children.Add(_folder);
        content.Children.Add(pick);
        content.Children.Add(_error);
        content.Children.Add(buttons);
        Content = content;
    }

    private void ShowCurrent() => _folder.Text = _selected ?? "Automatic (Steam, then GOG)";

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

    private async Task SaveAsync()
    {
        _save.IsEnabled = false;
        string? selected = _selected;
        var result = await Task.Run(() => _game.SaveChosenFolder(selected));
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
