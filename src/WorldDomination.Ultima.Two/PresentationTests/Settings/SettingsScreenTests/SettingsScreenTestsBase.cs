namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

public abstract class SettingsScreenTestsBase
{
    protected readonly List<DisplaySettings> _savedDisplays = [];

    protected readonly List<OriginalBugs> _saved = [];

    protected string? _problem;

    internal static readonly GameEnhancements AllOff = new() { SteadySound = false };

    internal static void MoveToDisplayRow(SettingsScreen screen, int index)
    {
        for (int i = 0; i < SettingsScreen.Switches.Count + SettingsScreen.Extras.Count + index; i++)
        {
            screen.Press(BiosKeys.Down);
        }
    }

    protected SettingsScreen OpenDisplay() => new(
        OriginalBugs.Faithful,
        _ => null,
        GameEnhancements.None,
        _ => null,
        new DisplaySettings(),
        display =>
        {
            if (_problem is null)
            {
                _savedDisplays.Add(display);
            }

            return _problem;
        });

    internal static List<string> Rows(SettingsScreen screen) => Enumerable.Range(0, 25).Select(screen.Screen.RowText).ToList();

    internal static List<BugSwitch> Many(int count, List<int>? flipped = null) =>
        Enumerable.Range(0, count)
            .Select(i => new BugSwitch($"SWITCH {i} ", $"DESCRIPTION {i}", _ => false, (bugs, _) =>
            {
                flipped?.Add(i);
                return bugs;
            }))
            .ToList();

    internal static SettingsScreen OpenWithExtras(Func<GameEnhancements, string?> save) => new(OriginalBugs.Faithful, _ => null, GameEnhancements.None, save);

    protected SettingsScreen OpenMany(int count) => new(OriginalBugs.Faithful, _ => null, Many(count));

    protected SettingsScreen Open() => new(OriginalBugs.Faithful, bugs =>
    {
        if (_problem is null)
        {
            _saved.Add(bugs);
        }

        return _problem;
    });
}
