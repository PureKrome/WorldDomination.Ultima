using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>The game list: one row per catalog game with its status, an (i) tooltip, a settings cog and a start button. Code only, no XAML.</summary>
internal sealed class MainWindow : Window
{
    private readonly UltimaOneGame _game;
    private readonly TextBlock _status = new() { Text = "Checking...", VerticalAlignment = VerticalAlignment.Center, MinWidth = 110 };
    private readonly Border _info = Circle("i");
    private readonly Button _start = new() { Content = "Start", IsEnabled = false, MinWidth = 70 };
    private int _refreshId;
    private bool _canStart;

    public MainWindow(UltimaOneGame game)
    {
        _game = game;
        Title = "WorldDomination Ultima";
        Width = 760;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var list = new StackPanel { Spacing = 8, Margin = new Thickness(16) };
        foreach (var entry in GameCatalog.Games)
        {
            list.Children.Add(entry.IsPlayable ? PlayableRow(entry) : ComingSoonRow(entry));
        }

        Content = list;
        Opened += async (_, _) => await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        // Only the newest refresh may show its result; an older, slower one is ignored.
        int id = ++_refreshId;
        _canStart = false;
        _status.Text = "Checking...";
        _start.IsEnabled = false;
        var status = await _game.CheckAsync(CancellationToken.None);
        if (id != _refreshId)
        {
            return;
        }

        _canStart = status.CanStart;
        _status.Text = status.Summary;
        _status.Foreground = status.Kind == StatusKind.Ready ? Brushes.LimeGreen : Brushes.OrangeRed;
        ToolTip.SetTip(_info, status.DetailsText);
        _info.IsVisible = true;
        _start.IsEnabled = _canStart;
    }

    private Border PlayableRow(GameEntry entry)
    {
        var settings = new Button { Content = "⚙", FontSize = 18, Padding = new Thickness(8, 2) };
        ToolTip.SetTip(settings, "Settings");
        settings.Click += async (_, _) =>
        {
            var dialog = new SettingsWindow(_game, entry.Title);
            if (await dialog.ShowDialog<bool>(this))
            {
                await RefreshAsync();
            }
        };

        _start.Click += async (_, _) =>
        {
            // Off the UI thread (folder probes can block); disabled until the start call returns so a double click cannot launch twice.
            _start.IsEnabled = false;
            string? error = await Task.Run(_game.Start);
            if (error is not null)
            {
                _status.Text = error;
            }

            _start.IsEnabled = _canStart;
        };

        _info.IsVisible = false;
        return Row(entry.Title, _status, _info, settings, _start);
    }

    private static Border ComingSoonRow(GameEntry entry) =>
        Row(
            entry.Title,
            new TextBlock { Text = GameStatus.ComingSoon.Summary, Foreground = Brushes.Gray, VerticalAlignment = VerticalAlignment.Center });

    private static Border Row(string title, params Control[] right)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        grid.Children.Add(new TextBlock { Text = title, FontSize = 16, VerticalAlignment = VerticalAlignment.Center });
        var end = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        end.Children.AddRange(right);
        Grid.SetColumn(end, 1);
        grid.Children.Add(end);
        return new Border
        {
            Child = grid,
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            BorderBrush = Brushes.Gray
        };
    }

    private static Border Circle(string text) => new()
    {
        Width = 22,
        Height = 22,
        CornerRadius = new CornerRadius(11),
        BorderThickness = new Thickness(1),
        BorderBrush = Brushes.Gray,
        Background = Brushes.Transparent,
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock
        {
            Text = text,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }
    };
}
