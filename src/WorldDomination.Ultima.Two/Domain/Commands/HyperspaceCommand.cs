namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>H</c>yperspace command (<c>cmd_H_hyperspace</c>, <c>3782-3793</c>): it prints <c>HYPER WHAT?</c> and jumps to <c>0a33</c>; it reads nothing and changes nothing. The real hyperwarp is the <c>H</c> key
/// inside the space flight (<c>6ec5</c>, <c>SpaceFlight</c>), a different routine. Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public static class HyperspaceCommand
{
    /// <summary>The text at <c>3785</c>.</summary>
    public const string Text = "HYPER WHAT?";

    /// <summary>Runs the command: no game state changes.</summary>
    public static CommandResult Run() => new(Text, CommandEnd.Completed);
}
