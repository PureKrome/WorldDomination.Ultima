using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// The pages of a game's options window: a short menu (the character button and one button per <see cref="OptionGroup"/>) and a page for each group with a Back button above it, so
/// no page lists every option. The window puts <see cref="Host"/> in its scrolling area and gives each page its rows once the options have loaded.
/// </summary>
internal sealed class OptionPages
{
    private readonly Button _back = new() { Content = "< Back", HorizontalAlignment = HorizontalAlignment.Left, IsVisible = false };
    private readonly TextBlock _heading = new() { FontWeight = FontWeight.Bold, FontSize = 16, IsVisible = false };
    private readonly StackPanel _body = new() { Spacing = 12 };
    private readonly Control _character;
    private readonly Dictionary<OptionGroup, List<Control>> _rows = [];
    private Control? _message;

    private readonly int _columns;

    public OptionPages(Control characterButton, int columns = 1)
    {
        _character = characterButton;
        _columns = columns;
        _back.Click += (_, _) => ShowMenu();
        Host = new StackPanel { Spacing = 12 };
        Host.Children.AddRange([_back, _heading, _body]);
        _body.Children.Add(new TextBlock { Text = "Loading..." });
    }

    /// <summary>The control the window shows.</summary>
    public StackPanel Host { get; }

    /// <summary>Replaces the menu's content with a message (the options cannot be shown) and no page buttons.</summary>
    public void ShowMessage(Control message)
    {
        _message = message;
        ShowMenu();
    }

    /// <summary>Sets the rows of every page, then shows the menu.</summary>
    public void SetRows(IEnumerable<(OptionGroup Group, Control Row)> rows)
    {
        _rows.Clear();
        _message = null;
        foreach (var (group, row) in rows)
        {
            if (!_rows.TryGetValue(group, out var list))
            {
                _rows[group] = list = [];
            }

            list.Add(row);
        }

        ShowMenu();
    }

    private void ShowMenu()
    {
        _back.IsVisible = false;
        _heading.IsVisible = false;
        _body.Children.Clear();
        _body.Children.Add(_character);
        if (_message is not null)
        {
            _body.Children.Add(_message);
            return;
        }

        foreach (var group in _rows.Keys.Order())
        {
            _body.Children.Add(PageButton(group));
        }
    }

    private Control PageButton(OptionGroup group)
    {
        var open = new Button { Content = OptionGroups.Title(group) + "...", HorizontalAlignment = HorizontalAlignment.Left };
        open.Click += (_, _) => ShowPage(group);
        var panel = new StackPanel { Spacing = 2 };
        panel.Children.Add(open);
        panel.Children.Add(new TextBlock { Text = OptionGroups.Summary(group), Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap });
        return panel;
    }

    private void ShowPage(OptionGroup group)
    {
        _back.IsVisible = true;
        _heading.Text = OptionGroups.Title(group);
        _heading.IsVisible = true;
        _body.Children.Clear();
        if (_columns == 1)
        {
            _body.Children.AddRange(_rows[group]);
            return;
        }

        // More than one column: the rows fill the grid left to right, so a long page fits the screen without scrolling.
        var grid = new UniformGrid { Columns = _columns };
        foreach (var row in _rows[group])
        {
            row.Margin = new Thickness(0, 0, 12, 10);
            grid.Children.Add(row);
        }

        _body.Children.Add(grid);
    }
}
