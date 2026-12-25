using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>The Ultima II row (U2-I): its status, an (i) tooltip, a settings cog, an "Edit character..." button and a Start button. A settings cog for the game folder and the port program; no options menu: the game's own window has the settings screen (F1).</summary>
internal sealed class UltimaTwoRow(UltimaTwoGame game)
{
    private readonly TextBlock _status = new() { Text = "Checking...", VerticalAlignment = VerticalAlignment.Center, MinWidth = 110 };
    private readonly Border _info = MainWindow.Circle("i");
    private readonly Button _settings = new() { Content = "⚙", FontSize = 18, Padding = new Thickness(8, 2) };
    private readonly Button _edit = new() { Content = "Edit character...", IsEnabled = false };
    private readonly Button _start = new() { Content = "Start", IsEnabled = false, MinWidth = 70 };
    private int _refreshId;
    private bool _canStart;
    private GameCheckReport? _report;

    public Border Create(string title)
    {
        _info.IsVisible = false;
        ToolTip.SetTip(_edit, "Change the saved character's name, race, class, sex, attributes, gold, food and items");
        ToolTip.SetTip(_settings, "Settings");
        _settings.Click += async (_, _) =>
        {
            if (TopLevel.GetTopLevel(_settings) is Window owner && await new UltimaTwoSettingsWindow(game, title).ShowDialog<bool>(owner))
            {
                await RefreshAsync();
            }
        };
        _edit.Click += async (_, _) => await EditCharacterAsync();
        _start.Click += async (_, _) =>
        {
            if (!_canStart)
            {
                return;
            }

            _start.IsEnabled = false;
            string? error = await Task.Run(game.Start);
            if (error is not null)
            {
                _status.Text = error;
            }

            _start.IsEnabled = _canStart;
        };
        return MainWindow.Row(title, _status, _info, _settings, _edit, _start);
    }

    // Needs the save and game folders the port's --check reported.
    private async Task EditCharacterAsync()
    {
        if (_report is null || TopLevel.GetTopLevel(_edit) is not Window owner)
        {
            return;
        }

        var menu = UltimaTwoCharacterEditMenu.TryOpen(_report.SaveDirectory, _report.GameDirectory, out string? error);
        if (menu is null)
        {
            _status.Text = error ?? "The save folder cannot be used.";
            return;
        }

        await new UltimaTwoCharacterEditWindow(menu).ShowDialog(owner);
    }

    public async Task RefreshAsync()
    {
        // Only the newest refresh may show its result.
        int id = ++_refreshId;
        _canStart = false;
        _start.IsEnabled = false;
        _edit.IsEnabled = false;
        _status.Text = "Checking...";
        var status = await game.CheckAsync(CancellationToken.None);
        if (id != _refreshId)
        {
            return;
        }

        _canStart = status.CanStart;
        _report = status.Report;
        _edit.IsEnabled = _report is not null;
        _status.Text = status.Summary;
        _status.Foreground = status.Kind == StatusKind.Ready ? Brushes.LimeGreen : Brushes.OrangeRed;
        ToolTip.SetTip(_info, status.DetailsText);
        _info.IsVisible = true;
        _start.IsEnabled = _canStart;
    }
}
