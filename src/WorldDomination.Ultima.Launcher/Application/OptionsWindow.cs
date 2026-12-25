using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// A game's options menu (U1-10): one control per option of the game's descriptor, a "Skip this menu" check box, Start and Close. Every change is saved
/// at once, so there is no Save button. Closes with true when Start was pressed; <see cref="Changed"/> says whether an option was saved.
/// </summary>
internal sealed class OptionsWindow : Window
{
    private readonly UltimaOneGame _game;
    private readonly StackPanel _options = new() { Spacing = 12 };
    private readonly TextBlock _error = new() { Foreground = Brushes.OrangeRed, TextWrapping = TextWrapping.Wrap };
    private readonly CheckBox _skip = new() { Content = "Skip this menu", IsEnabled = false };
    private OptionsMenu? _menu;
    private readonly GameCheckReport? _report;
    private bool _reverting;

    public OptionsWindow(UltimaOneGame game, string title, bool canStart, GameCheckReport? report = null)
    {
        _game = game;
        _report = report;
        Title = $"Options - {title}";
        Icon = LauncherIcon.Window;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        _options.Children.Add(new TextBlock { Text = "Loading..." });

        var start = new Button { Content = "Start", IsDefault = true, IsEnabled = canStart };
        start.Click += (_, _) => Close(true);
        var close = new Button { Content = "Close", IsCancel = true };
        close.Click += (_, _) => Close(false);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.AddRange([start, close]);

        // The options and the character button scroll; the check box, notes, error and buttons stay in view at the bottom (#284), so a short screen
        // never pushes Start and Close off the window.
        var scrolling = new StackPanel { Spacing = 12, Margin = new Thickness(0, 0, 12, 0) };
        scrolling.Children.Add(_options);
        scrolling.Children.Add(CharacterButton());
        var pinned = new StackPanel { Spacing = 12, Margin = new Thickness(0, 12, 0, 0) };
        pinned.Children.Add(_skip);
        pinned.Children.Add(new TextBlock { Text = "To see this menu again, use Options on the game list.", Foreground = Brushes.Gray });
        pinned.Children.Add(_error);
        pinned.Children.Add(buttons);
        DockPanel.SetDock(pinned, Dock.Bottom);
        var content = new DockPanel { Margin = new Thickness(16) };
        content.Children.Add(pinned);
        content.Children.Add(new ScrollViewer { Content = scrolling, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        Content = content;
        Opened += (_, _) => KeepOnScreen();

        // The window changes size when the options load, so it is kept on the screen after every size change.
        PropertyChanged += (_, e) =>
        {
            if (e.Property == ClientSizeProperty)
            {
                KeepOnScreen();
            }
        };

        // Reading the descriptor and the files can block, so it is done off the UI thread after the window opens.
        Opened += async (_, _) =>
        {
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

    // Keeps the window inside the screen's usable area (#284); the options list then scrolls instead of the window running off the screen.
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

    // The "Edit character" action (U1-18): needs the save and game folders the port's --check reported.
    private Button CharacterButton()
    {
        var edit = new Button { Content = "Edit character...", IsEnabled = _report is not null, HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(edit, _report is null ? "The game has not been checked yet." : "Change a saved character's race, class, sex, attributes, gold, food and items");
        edit.Click += async (_, _) =>
        {
            if (_report is null)
            {
                return;
            }

            var menu = CharacterEditMenu.TryOpen(_report.SaveDirectory, _report.GameDirectory, out string? error);
            if (menu is null)
            {
                _error.Text = error ?? "The save folder cannot be used.";
                return;
            }

            _error.Text = string.Empty;
            await new CharacterEditWindow(menu).ShowDialog(this);
        };
        return edit;
    }

    /// <summary>True when an option was saved (the game folder may have changed), so the caller refreshes the game's status.</summary>
    public bool Changed { get; private set; }

    private void Build(OptionsMenu menu)
    {
        _options.Children.Clear();
        if (menu.DisabledReason is not null)
        {
            _options.Children.Add(new TextBlock { Text = menu.DisabledReason, Foreground = Brushes.OrangeRed, TextWrapping = TextWrapping.Wrap });
            return;
        }

        foreach (var option in menu.Options)
        {
            var row = new StackPanel { Spacing = 4 };
            if (option.Kind != OptionKind.Bool)
            {
                row.Children.Add(new TextBlock { Text = option.Label, FontWeight = FontWeight.Bold });
            }

            row.Children.Add(Editor(menu, option));
            _options.Children.Add(row);
        }
    }

    private Control Editor(OptionsMenu menu, OptionDescriptor option)
    {
        var value = menu.ValueOf(option.Id);
        switch (option.Kind)
        {
            case OptionKind.Bool:
                var box = new CheckBox { Content = option.Label, IsChecked = value is OptionValue.Bool { Value: true } };
                box.IsCheckedChanged += async (_, _) =>
                {
                    if (!_reverting && !await SetAsync(option, new OptionValue.Bool(box.IsChecked == true)))
                    {
                        Revert(() => box.IsChecked = menu.ValueOf(option.Id) is OptionValue.Bool { Value: true });
                    }
                };
                return box;
            case OptionKind.Choice:
                var choices = option.Choices ?? [];
                var combo = new ComboBox { ItemsSource = choices.Select(choice => choice.Label).ToList() };
                combo.SelectedIndex = choices.ToList().FindIndex(choice => value is OptionValue.Text text && choice.Value == text.Value);
                combo.SelectionChanged += async (_, _) =>
                {
                    if (!_reverting && combo.SelectedIndex >= 0
                        && !await SetAsync(option, new OptionValue.Text(choices[combo.SelectedIndex].Value)))
                    {
                        Revert(() => combo.SelectedIndex = choices.ToList().FindIndex(choice => menu.ValueOf(option.Id) is OptionValue.Text text && choice.Value == text.Value));
                    }
                };
                return combo;
            case OptionKind.Int:
                var number = new NumericUpDown
                {
                    Minimum = option.Min ?? int.MinValue,
                    Maximum = option.Max ?? int.MaxValue,
                    Increment = 1,
                    FormatString = "0",
                    Value = value is OptionValue.Int integer ? integer.Value : null
                };
                number.ValueChanged += async (_, e) =>
                {
                    if (!_reverting && e.NewValue is { } changed && !await SetAsync(option, new OptionValue.Int((int)changed)))
                    {
                        Revert(() => number.Value = menu.ValueOf(option.Id) is OptionValue.Int integer ? integer.Value : null);
                    }
                };
                return number;
            default:
                return FolderEditor(option, value as OptionValue.Text);
        }
    }

    // A folder option: the current path (or the automatic default), a folder picker and a way back to the default. No typed paths.
    private StackPanel FolderEditor(OptionDescriptor option, OptionValue.Text? value)
    {
        var path = new TextBlock { Text = FolderText(value?.Value), TextWrapping = TextWrapping.Wrap };
        var choose = new Button { Content = "Choose folder..." };
        choose.Click += async (_, _) =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = $"Choose: {option.Label}", AllowMultiple = false });
            string? picked = folders.Count == 1 ? folders[0].TryGetLocalPath() : null;
            if (picked is not null && await SetAsync(option, new OptionValue.Text(picked)))
            {
                path.Text = FolderText(picked);
            }
        };
        var automatic = new Button { Content = "Use automatic detection" };
        automatic.Click += async (_, _) =>
        {
            if (await SetAsync(option, null))
            {
                path.Text = FolderText(null);
            }
        };
        var pick = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        pick.Children.AddRange([choose, automatic]);
        var row = new StackPanel { Spacing = 4 };
        row.Children.AddRange([path, pick]);
        return row;
    }

    private static string FolderText(string? path) => path ?? "Automatic (Steam, then GOG)";

    private async Task<bool> SetAsync(OptionDescriptor option, OptionValue? value)
    {
        var menu = _menu;
        if (menu is null)
        {
            return false;
        }

        _error.Text = string.Empty;
        var result = await Task.Run(() => menu.Set(option.Id, value));
        switch (result)
        {
            case SaveResult.Failed failed:
                _error.Text = failed.Reason;
                return false;
            default:
                Changed = true;
                return true;
        }
    }

    private async Task SaveSkipAsync()
    {
        bool skip = _skip.IsChecked == true;
        _error.Text = string.Empty;
        var result = await Task.Run(() => _game.SaveSkipOptionsMenu(skip));
        if (result is SaveResult.Failed failed)
        {
            _error.Text = failed.Reason;
            Revert(() => _skip.IsChecked = !skip);
        }
    }

    // Puts a control back to the saved value after a failed save, without that change saving again.
    private void Revert(Action restore)
    {
        _reverting = true;
        try
        {
            restore();
        }
        finally
        {
            _reverting = false;
        }
    }
}
