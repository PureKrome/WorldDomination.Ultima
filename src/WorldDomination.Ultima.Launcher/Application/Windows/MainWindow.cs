namespace WorldDomination.Ultima.Launcher.Application.Windows;

/// <summary>The game list: one row per catalog game with its status, an (i) tooltip, a settings cog and a start button. Code only, no XAML.</summary>
internal sealed class MainWindow : Window
{
    private readonly UltimaOneGame _game;
    private readonly UltimaTwoRow _two;
    private readonly TextBlock _status = new() { Text = "Checking...", VerticalAlignment = VerticalAlignment.Center, MinWidth = 110 };
    private readonly Border _info = Circle("i");
    private readonly Button _start = new() { Content = "Start", IsEnabled = false, MinWidth = 70 };
    private readonly LauncherFlow _flow;
    private readonly Button _options = new() { Content = "Options" };
    private readonly Button _settings = new() { Content = "⚙", FontSize = 18, Padding = new Thickness(8, 2) };
    private int _refreshId;
    private bool _busy;
    private bool _canStart;
    private GameCheckReport? _report;

    public MainWindow(UltimaOneGame game, UltimaTwoGame two)
    {
        _game = game;
        _two = new UltimaTwoRow(two);
        _flow = new LauncherFlow(id => id == GameCatalog.UltimaOneId && game.SkipOptionsMenu);
        Title = "World-Domination: Ultima 1-4 Series";
        Icon = LauncherIcon.Window;
        Width = 760;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var list = new StackPanel { Spacing = 8, Margin = new Thickness(16) };
        if (GameBanner.Create() is { } banner)
        {
            list.Children.Add(new Border { Child = banner, CornerRadius = new CornerRadius(6), ClipToBounds = true, Margin = new Thickness(0, 0, 0, 8) });
        }

        foreach (var entry in GameCatalog.Games)
        {
            list.Children.Add(entry.Id == GameCatalog.UltimaTwoId && entry.IsPlayable ? _two.Create(entry.Title)
                : entry.IsPlayable ? PlayableRow(entry) : entry.Website is { } website ? WebsiteRow(entry.Title, website) : ComingSoonRow(entry));
        }

        list.Children.Add(new TextBlock { Text = ProductVersion.Label(ProductVersion.Current), Foreground = Brushes.Gray, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right });
        Content = list;
        Opened += async (_, _) => await Task.WhenAll(RefreshAsync(), _two.RefreshAsync());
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
        _report = status.Report;
        _status.Text = status.Summary;
        _status.Foreground = status.Kind == StatusKind.Ready ? Brushes.LimeGreen : Brushes.OrangeRed;
        ToolTip.SetTip(_info, status.DetailsText);
        _info.IsVisible = true;
        _start.IsEnabled = _canStart;
    }

    private Border PlayableRow(GameEntry entry)
    {
        _settings.Click += async (_, _) =>
        {
            if (_busy)
            {
                return;
            }

            var dialog = new SettingsWindow(_game, entry.Title);
            if (await dialog.ShowDialog<bool>(this))
            {
                await RefreshAsync();
            }
        };

        ToolTip.SetTip(_settings, "Settings");
        ToolTip.SetTip(_options, "Open the options menu, even when it is skipped");
        _options.Click += async (_, _) => await RunFlowAsync(entry, openOptions: true);

        // Skip set: straight to starting. Otherwise the options menu opens first (U1-10).
        _start.Click += async (_, _) => await RunFlowAsync(entry, openOptions: false);

        _info.IsVisible = false;
        return Row(entry.Title, _status, _info, _settings, _options, _start);
    }

    // Runs the flow from the game list to its end: shows the options menu when that is the step, then starts the game when asked to.
    // The row's buttons stay off for the whole run, so no click can reach the flow out of order; the status is refreshed only after it is back on the list.
    private async Task RunFlowAsync(GameEntry entry, bool openOptions)
    {
        if (_busy || _flow.Step != FlowStep.GameList)
        {
            return;
        }

        SetBusy(true);
        bool changed = false;
        try
        {
            if (openOptions)
            {
                _flow.OpenOptions(entry.Id);
            }
            else
            {
                _flow.Choose(entry.Id);
            }

            if (_flow.Step == FlowStep.OptionsMenu)
            {
                var dialog = new OptionsWindow(_game, entry.Title, _canStart, _report);
                if (await dialog.ShowDialog<bool>(this))
                {
                    _flow.StartFromMenu();
                }

                changed = dialog.Changed;
            }

            if (_flow.Step == FlowStep.Starting)
            {
                // Off the UI thread (folder probes can block).
                string? error = _canStart ? await Task.Run(_game.Start) : "The game is not ready to start.";
                if (error is not null)
                {
                    _status.Text = error;
                }
            }
        }
        finally
        {
            switch (_flow.Step)
            {
                case FlowStep.OptionsMenu:
                    _flow.CloseMenu();
                    break;
                case FlowStep.Starting:
                    _flow.Finish();
                    break;
            }

            SetBusy(false);
        }

        if (changed)
        {
            await RefreshAsync();
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _options.IsEnabled = !busy;
        _settings.IsEnabled = !busy;
        _start.IsEnabled = !busy && _canStart;
    }

    // A game played on a web page: one button that opens it in the default browser.
    // If the browser does not open, the row says so (with the address in its tooltip) instead of crashing the launcher.
    private Border WebsiteRow(string title, Uri website)
    {
        var failed = new TextBlock { Text = "Could not open the browser", Foreground = Brushes.OrangeRed, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
        ToolTip.SetTip(failed, website.ToString());
        var open = new Button { Content = "Play online", MinWidth = 70 };
        ToolTip.SetTip(open, website.ToString());
        open.Click += async (_, _) => failed.IsVisible = !await TryOpenAsync(website);
        return Row(title, failed, open);
    }

    private async Task<bool> TryOpenAsync(Uri website)
    {
        try
        {
            return await Launcher.LaunchUriAsync(website);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    private static Border ComingSoonRow(GameEntry entry) =>
        Row(
            entry.Title,
            new TextBlock { Text = GameStatus.ComingSoon.Summary, Foreground = Brushes.Gray, VerticalAlignment = VerticalAlignment.Center });

    internal static Border Row(string title, params Control[] right)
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

    internal static Border Circle(string text) => new()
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
