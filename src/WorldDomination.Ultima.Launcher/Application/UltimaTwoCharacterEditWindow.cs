using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// The Ultima II "Edit character" window: the one character in <c>PLAYER</c>, its name and the values <see cref="PlayerFields"/> lists. Nothing is written until Save,
/// and only what changed is written.
/// </summary>
internal sealed class UltimaTwoCharacterEditWindow : Window
{
    private readonly UltimaTwoCharacterEditMenu _menu;
    private readonly TextBox _name = new() { MaxLength = PlayerRecord.NameLength, MinWidth = 160 };
    private readonly StackPanel _fields = new() { Spacing = 6 };
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button _save = new() { Content = "Save", IsEnabled = false, IsDefault = true };
    private readonly Dictionary<string, int> _chosen = new(StringComparer.OrdinalIgnoreCase);
    private PlayerSnapshot? _loaded;

    public UltimaTwoCharacterEditWindow(UltimaTwoCharacterEditMenu menu)
    {
        _menu = menu;
        Title = "Edit character - Ultima II";
        Icon = LauncherIcon.Window;
        Width = 560;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _save.Click += async (_, _) => await SaveAsync();
        var close = new Button { Content = "Close", IsCancel = true };
        close.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.AddRange([_save, close]);

        var top = new StackPanel { Margin = new Thickness(16, 16, 16, 8), Spacing = 8 };
        top.Children.Add(new TextBlock
        {
            Text = "Change the character's values and press Save. Close the game first: if it is running, it holds its own copy and its next save overwrites your edit.",
            TextWrapping = TextWrapping.Wrap,
        });
        var bottom = new StackPanel { Spacing = 8, Margin = new Thickness(16, 8, 16, 16) };
        bottom.Children.AddRange([_message, buttons]);

        var layout = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        layout.Children.Add(top);
        layout.Children.Add(bottom);
        layout.Children.Add(new ScrollViewer { Content = _fields, Padding = new Thickness(16, 0) });
        Content = layout;

        Opened += async (_, _) => await LoadAsync();
    }

    /// <summary>True when the file was rewritten.</summary>
    public bool Changed { get; private set; }

    private async Task LoadAsync()
    {
        // The name box is reused by every Build, so it must leave its old row first: a control can have only one parent (reloading after Save used to crash here).
        (_name.Parent as Panel)?.Children.Remove(_name);
        _fields.Children.Clear();
        _chosen.Clear();
        _loaded = null;
        _save.IsEnabled = false;
        Say(string.Empty, isError: false);
        var loaded = await Task.Run(() => (Snapshot: _menu.Load(out string? problem), Problem: problem));
        if (loaded.Snapshot is null)
        {
            Say(loaded.Problem ?? "The character could not be read.", isError: true);
            return;
        }

        _loaded = loaded.Snapshot;
        Build(_loaded);
        _save.IsEnabled = true;
    }

    private void Build(PlayerSnapshot snapshot)
    {
        _fields.Children.Add(Heading("Name"));
        _name.Text = snapshot.Name;
        var nameRow = new Grid { ColumnDefinitions = new ColumnDefinitions("220,*") };
        var nameLabel = new TextBlock { Text = $"Name (up to {PlayerRecord.NameLength} letters, upper case)", VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(_name, 1);
        nameRow.Children.AddRange([nameLabel, _name]);
        _fields.Children.Add(nameRow);

        foreach (var group in PlayerFields.All.GroupBy(field => field.Group))
        {
            _fields.Children.Add(Heading(group.Key.ToString()));
            foreach (var field in group)
            {
                _fields.Children.Add(Row(field, snapshot.Values[field.Id]));
            }
        }
    }

    private static TextBlock Heading(string text) => new() { Text = text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 0) };

    private Grid Row(PlayerField field, int value)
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
            // A stored value outside the bounds (hit points or food of 0) is shown as it is, not as the nearest bound.
            var number = new NumericUpDown { Minimum = Math.Min(field.Minimum, value), Maximum = Math.Max(field.Maximum, value), Increment = 1, FormatString = "0", Value = value, MinWidth = 160 };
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
        string name = _name.Text ?? string.Empty;
        var chosen = new Dictionary<string, int>(_chosen, StringComparer.OrdinalIgnoreCase);
        var result = await Task.Run(() => _menu.Save(loaded, name, chosen));
        switch (result)
        {
            case PlayerEditResult.Applied applied:
                bool wrote = !applied.Record.AsSpan().SequenceEqual(loaded.Record);
                Changed = Changed || wrote;
                await LoadAsync();
                Say(wrote ? "Saved. The old file is kept as PLAYER.bak." : "Nothing was changed.", isError: false);
                return;
            case PlayerEditResult.Rejected rejected:
                Say(string.Join(Environment.NewLine, rejected.Errors), isError: true);
                break;
            case PlayerEditResult.Failed failed:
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
