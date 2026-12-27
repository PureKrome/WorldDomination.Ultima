using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// The options window for Ultima II (#285), laid out as Ultima I's: a short menu ("Edit character...", "Main game settings..." and "In-game settings...") and a page behind each button, in two columns. The main page holds a labelled drop-down per window choice (size, scaling, pixel shape) and a check box for full screen; the in-game page holds one check box per fix switch and optional extra of the port's settings screen.
/// Every change is saved at once to the port's <c>settings.json</c>, so there is no Save button, and the game reads it at its next start. The list scrolls and the window is kept
/// inside the screen, so the Close button is always in view.
/// </summary>
internal sealed class UltimaTwoOptionsWindow : Window
{
    private readonly UltimaTwoGame _game;
    private readonly Func<GameCheckReport?> _report;
    private readonly OptionPages _pages;
    private readonly TextBlock _error = new() { Foreground = Brushes.OrangeRed, TextWrapping = TextWrapping.Wrap };
    private readonly CheckBox _skip = new() { Content = "Skip this menu", IsEnabled = false };
    private OptionsMenu? _menu;
    private bool _reverting;

    public UltimaTwoOptionsWindow(UltimaTwoGame game, string title, bool canStart, Func<GameCheckReport?> report)
    {
        _game = game;
        _report = report;
        Title = $"Options - {title}";
        Icon = LauncherIcon.Window;
        Width = 1000;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var start = new Button { Content = "Start", IsDefault = true, IsEnabled = canStart };
        start.Click += (_, _) => Close(true);
        var close = new Button { Content = "Close", IsCancel = true };
        close.Click += (_, _) => Close(false);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.AddRange([start, close]);

        _pages = new OptionPages(CharacterButton(), columns: 2);
        _pages.Host.Margin = new Thickness(0, 0, 12, 0);
        var scrolling = _pages.Host;
        var pinned = new StackPanel { Spacing = 12, Margin = new Thickness(0, 12, 0, 0) };
        pinned.Children.Add(_skip);
        pinned.Children.Add(new TextBlock { Text = "To see this menu again, use Options on the game list.", Foreground = Brushes.Gray });
        pinned.Children.Add(new TextBlock { Text = "Changes are saved at once and apply the next time the game starts.", Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap });
        pinned.Children.Add(_error);
        pinned.Children.Add(buttons);
        DockPanel.SetDock(pinned, Dock.Bottom);
        var content = new DockPanel { Margin = new Thickness(16) };
        content.Children.Add(pinned);
        content.Children.Add(new ScrollViewer { Content = scrolling, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        Content = content;

        // The window changes size when the list loads, so it is kept on the screen after every size change.
        PropertyChanged += (_, e) =>
        {
            if (e.Property == ClientSizeProperty)
            {
                KeepOnScreen();
            }
        };

        // Reading the settings file can block, so it is done off the UI thread after the window opens.
        Opened += async (_, _) =>
        {
            KeepOnScreen();
            (_menu, bool skip) = await Task.Run(() => (_game.LoadOptionsMenu(), _game.SkipOptionsMenu));
            Build(_menu);
            _skip.IsChecked = skip;
            _skip.IsEnabled = true;
            _skip.IsCheckedChanged += async (_, _) =>
            {
                if (!_reverting)
                {
                    await SaveSkipAsync();
                }
            };
        };
    }

    // Keeps the window inside the screen's usable area: its height is capped and, when it opens centred on its owner, it is moved up so no part of it sits under the taskbar.
    private void KeepOnScreen()
    {
        if (Screens.ScreenFromWindow(this) is not { } screen)
        {
            return;
        }

        var area = screen.WorkingArea;
        MaxHeight = Math.Max(300, area.Height / screen.Scaling * 0.95);
        int height = (int)((FrameSize?.Height ?? Height) * screen.Scaling);
        int top = Math.Max(area.Y, Math.Min(Position.Y, area.Bottom - height));
        if (top != Position.Y)
        {
            Position = new PixelPoint(Position.X, top);
        }
    }

    // Needs the save and game folders the port's --check reported.
    private Button CharacterButton()
    {
        var edit = new Button { Content = "Edit character...", HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(edit, "Change the saved character's name, race, class, sex, attributes, gold, food and items");
        edit.Click += async (_, _) =>
        {
            if (_report() is not { } report)
            {
                _error.Text = "The game has not been checked yet, so its save folder is not known.";
                return;
            }

            var menu = UltimaTwoCharacterEditMenu.TryOpen(report.SaveDirectory, report.GameDirectory, out string? error);
            if (menu is null)
            {
                _error.Text = error ?? "The save folder cannot be used.";
                return;
            }

            _error.Text = string.Empty;
            await new UltimaTwoCharacterEditWindow(menu).ShowDialog(this);
        };
        return edit;
    }

    private async Task SaveSkipAsync()
    {
        bool skip = _skip.IsChecked == true;
        _error.Text = string.Empty;
        var result = await Task.Run(() => _game.SaveSkipOptionsMenu(skip));
        if (result is SaveResult.Failed failed)
        {
            _error.Text = failed.Reason;
            _reverting = true;
            try
            {
                _skip.IsChecked = !skip;
            }
            finally
            {
                _reverting = false;
            }
        }
    }

    private void Build(OptionsMenu menu)
    {
        _pages.SetRows(menu.Options.Select(option => (OptionGroups.Of(option.Id), Row(menu, option))));
    }

    // A switch is a check box that carries its own label; a choice is a label above a combo box, as in Ultima I's options window.
    private Control Row(OptionsMenu menu, OptionDescriptor option)
    {
        if (option.Kind == OptionKind.Choice)
        {
            var row = new StackPanel { Spacing = 4 };
            row.Children.Add(new TextBlock { Text = option.Label, FontWeight = FontWeight.Bold });
            row.Children.Add(ChoiceEditor(menu, option));
            return row;
        }

        var box = new CheckBox { Content = option.Label, IsChecked = menu.ValueOf(option.Id) is OptionValue.Bool { Value: true } };
        box.IsCheckedChanged += (_, _) =>
        {
            if (!_reverting)
            {
                Save(menu, option, new OptionValue.Bool(box.IsChecked == true), () => box.IsChecked = menu.ValueOf(option.Id) is OptionValue.Bool { Value: true });
            }
        };
        return box;
    }

    private ComboBox ChoiceEditor(OptionsMenu menu, OptionDescriptor option)
    {
        var choices = option.Choices ?? [];
        int IndexOfSaved() => choices.ToList().FindIndex(choice => menu.ValueOf(option.Id) is OptionValue.Text text && choice.Value == text.Value);
        var combo = new ComboBox { ItemsSource = choices.Select(choice => choice.Label).ToList(), SelectedIndex = IndexOfSaved() };
        combo.SelectionChanged += (_, _) =>
        {
            if (!_reverting && combo.SelectedIndex >= 0)
            {
                Save(menu, option, new OptionValue.Text(choices[combo.SelectedIndex].Value), () => combo.SelectedIndex = IndexOfSaved());
            }
        };
        return combo;
    }

    private void Save(OptionsMenu menu, OptionDescriptor option, OptionValue value, Action revert)
    {
        _error.Text = string.Empty;
        var result = menu.Set(option.Id, value);
        if (result is SaveResult.Failed failed)
        {
            _error.Text = failed.Reason;

            // Puts the editor back to the saved value, without that change saving again.
            _reverting = true;
            try
            {
                revert();
            }
            finally
            {
                _reverting = false;
            }
        }
    }
}
