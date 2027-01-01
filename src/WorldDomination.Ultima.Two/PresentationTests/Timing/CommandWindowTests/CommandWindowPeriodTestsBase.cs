namespace WorldDomination.Ultima.Two.PresentationTests.Timing.CommandWindowTests;

public abstract class CommandWindowPeriodTestsBase
{
    protected readonly TextScreen _screen = new();

    protected readonly CommandWindow _window;

    public CommandWindowPeriodTestsBase() => _window = new CommandWindow(_screen);
}
