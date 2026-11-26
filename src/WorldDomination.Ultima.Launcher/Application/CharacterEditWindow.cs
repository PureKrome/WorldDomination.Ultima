using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// The "Edit character" window (U1-18, #165): pick a save slot, change the fields the original game bounds, and save. The slot is rewritten with the
/// same staged write the game uses on <c>Q</c>; nothing is written until Save. The name and the seed word are not shown because they are never edited.
/// </summary>
internal sealed class CharacterEditWindow : Window
{
    private readonly CharacterEditMenu _menu;
    private readonly ComboBox _slots = new() { MinWidth = 240 };
    private readonly StackPanel _fields = new() { Spacing = 6 };
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button _save = new() { Content = "Save", IsEnabled = false, IsDefault = true };
    private readonly Dictionary<string, int> _chosen = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<CharacterSlotLine> _lines = [];
    private CharacterSnapshot? _loaded;
    private int _slot;
    private bool _building;

    public CharacterEditWindow(CharacterEditMenu menu)
    {
        _menu = menu;
        Title = "Edit character";
        Icon = LauncherIcon.Window;
        Width = 560;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _save.Click += async (_, _) => await SaveAsync();
        var close = new Button { Content = "Close", IsCancel = true };
        close.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.AddRange([_save, close]);

        var top = new StackPanel { Spacing = 8, Margin = new Thickness(16, 16, 16, 8) };
        top.Children.Add(new TextBlock { Text = "Choose a character, change its values and press Save. Close the game first: if it is running, its next Q is refused because the slot changed, so your edit stays on disk and the game reports an error.", TextWrapping = TextWrapping.Wrap });
        top.Children.Add(_slots);
        var bottom = new StackPanel { Spacing = 8, Margin = new Thickness(16, 8, 16, 16) };
        bottom.Children.AddRange([_message, buttons]);

        var layout = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        layout.Children.Add(top);
        layout.Children.Add(bottom);
        layout.Children.Add(new ScrollViewer { Content = _fields, Padding = new Thickness(16, 0) });
        Content = layout;

        _slots.SelectionChanged += async (_, _) => await LoadSelectedAsync();
        Opened += async (_, _) => await ShowSlotsAsync();
    }

    /// <summary>True when a slot was rewritten.</summary>
    public bool Changed { get; private set; }

    private async Task ShowSlotsAsync()
    {
        _lines = await Task.Run(_menu.Slots);
        _building = true;
        _slots.ItemsSource = _lines.Select(line => line.Text).ToList();
        _building = false;
        int first = _lines.ToList().FindIndex(line => line.CanEdit);
        if (first >= 0)
        {
            _slots.SelectedIndex = first;
        }
        else
        {
            Say("No save slot holds a character.", isError: true);
        }
    }

    private async Task LoadSelectedAsync()
    {
        if (_building || _slots.SelectedIndex < 0)
        {
            return;
        }

        var line = _lines[_slots.SelectedIndex];
        _fields.Children.Clear();
        _chosen.Clear();
        _loaded = null;
        _save.IsEnabled = false;
        Say(string.Empty, isError: false);
        if (!line.CanEdit)
        {
            Say(line.Problem ?? "That slot is empty.", isError: true);
            return;
        }

        var loaded = await Task.Run(() => (Snapshot: _menu.Load(line.Slot, out string? problem), Problem: problem));
        if (loaded.Snapshot is null)
        {
            Say(loaded.Problem ?? "The slot could not be read.", isError: true);
            return;
        }

        _loaded = loaded.Snapshot;
        _slot = line.Slot;
        Build(_loaded);
        _save.IsEnabled = true;
    }

    private void Build(CharacterSnapshot snapshot)
    {
        foreach (var group in CharacterFields.All.GroupBy(field => field.Group))
        {
            _fields.Children.Add(new TextBlock { Text = group.Key.ToString(), FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 0) });
            foreach (var field in group)
            {
                _fields.Children.Add(Row(field, snapshot.Values[field.Id]));
            }
        }
    }

    private Control Row(CharacterField field, int value)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("220,*") };
        var label = new TextBlock { Text = field.Choices is null ? $"{field.Label} ({field.Minimum} to {field.Maximum})" : field.Label, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(label, field.Source);
        Control editor;
        if (field.Choices is { } choices)
        {
            var combo = new ComboBox { ItemsSource = choices.ToList(), SelectedIndex = Math.Clamp(value - field.Minimum, 0, choices.Count - 1), MinWidth = 160 };
            combo.SelectionChanged += (_, _) =>
            {
                if (combo.SelectedIndex >= 0)
                {
                    _chosen[field.Id] = field.Minimum + combo.SelectedIndex;
                }
            };
            editor = combo;
        }
        else
        {
            var number = new NumericUpDown { Minimum = field.Minimum, Maximum = field.Maximum, Increment = 1, FormatString = "0", Value = Math.Clamp(value, field.Minimum, field.Maximum), MinWidth = 160 };
            number.ValueChanged += (_, e) =>
            {
                if (e.NewValue is { } changed)
                {
                    _chosen[field.Id] = (int)changed;
                }
            };
            editor = number;
        }

        Grid.SetColumn(editor, 1);
        grid.Children.AddRange([label, editor]);
        return grid;
    }

    private async Task SaveAsync()
    {
        if (_loaded is not { } loaded)
        {
            return;
        }

        _save.IsEnabled = false;
        int slot = _slot;
        var chosen = new Dictionary<string, int>(_chosen, StringComparer.OrdinalIgnoreCase);
        var result = await Task.Run(() => _menu.Save(slot, loaded, chosen));
        switch (result)
        {
            case CharacterEditResult.Applied:
                bool wrote = chosen.Any(pair => !loaded.Values.TryGetValue(pair.Key, out int before) || before != pair.Value);
                Changed = Changed || wrote;
                await LoadSelectedAsync();
                Say(wrote ? "Saved." : "Nothing was changed.", isError: false);
                return;
            case CharacterEditResult.Rejected rejected:
                Say(string.Join(Environment.NewLine, rejected.Errors), isError: true);
                break;
            case CharacterEditResult.Failed failed:
                Say(failed.Reason, isError: true);
                break;
        }

        _save.IsEnabled = true;
    }

    private void Say(string text, bool isError)
    {
        _message.Text = text;
        _message.Foreground = isError ? Brushes.OrangeRed : Brushes.LimeGreen;
    }
}
