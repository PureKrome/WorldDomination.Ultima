using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>The Ultima II row (U2-I): its status, an (i) tooltip, a settings cog, an Options button (the fix switches and extras, and "Edit character...", #285) and a Start button. The settings cog is for the game folder and the port program.</summary>
internal sealed class UltimaTwoRow(UltimaTwoGame game)
{
    private readonly TextBlock _status = new() { Text = "Checking...", VerticalAlignment = VerticalAlignment.Center, MinWidth = 110 };
    private readonly Border _info = MainWindow.Circle("i");
    private readonly Button _settings = new() { Content = "⚙", FontSize = 18, Padding = new Thickness(8, 2) };
    private readonly Button _options = new() { Content = "Options" };
    private readonly Button _start = new() { Content = "Start", IsEnabled = false, MinWidth = 70 };
    private int _refreshId;
    private bool _canStart;
    private GameCheckReport? _report;
    private readonly LauncherFlow _flow = new(_ => game.SkipOptionsMenu);
    private bool _busy;

    public Border Create(string title)
    {
        _info.IsVisible = false;
        ToolTip.SetTip(_options, "Fix switches, optional extras and character editing");
        ToolTip.SetTip(_settings, "Settings");
        _settings.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(_settings) is Window owner && await new UltimaTwoSettingsWindow(game, title).ShowDialog<bool>(owner))
            {
                await RefreshAsync();
            }
        };
        _options.Click += async (_, _) => await RunFlowAsync(title, openOptions: true);

        // Skip set: straight to starting. Otherwise the options menu opens first, as for Ultima I.
        _start.Click += async (_, _) => await RunFlowAsync(title, openOptions: false);
        return MainWindow.Row(title, _status, _info, _settings, _options, _start);
    }

    // Runs the flow from the game list to its end; the buttons stay off meanwhile so no click reaches the flow out of order.
    private async Task RunFlowAsync(string title, bool openOptions)
    {
        if (_busy || _flow.Step != FlowStep.GameList || TopLevel.GetTopLevel(_start) is not Window owner)
        {
            return;
        }

        SetBusy(true);
        try
        {
            if (openOptions)
            {
                _flow.OpenOptions(GameCatalog.UltimaTwoId);
            }
            else
            {
                _flow.Choose(GameCatalog.UltimaTwoId);
            }

            if (_flow.Step == FlowStep.OptionsMenu && await new UltimaTwoOptionsWindow(game, title, _canStart, () => _report).ShowDialog<bool>(owner))
            {
                _flow.StartFromMenu();
            }

            if (_flow.Step == FlowStep.Starting)
            {
                string? error = _canStart ? await Task.Run(game.Start) : "The game is not ready to start.";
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
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _options.IsEnabled = !busy;
        _settings.IsEnabled = !busy;
        _start.IsEnabled = !busy && _canStart;
    }

    public async Task RefreshAsync()
    {
        // Only the newest refresh may show its result.
        int id = ++_refreshId;
        _canStart = false;
        _start.IsEnabled = false;
        _status.Text = "Checking...";
        var status = await game.CheckAsync(CancellationToken.None);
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
}
