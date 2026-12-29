namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>P</c>ass command (<c>cmd_P_pass</c>, <c>3dbc-3dc6</c>): it prints <c>PASS</c> and jumps to <c>0a33</c>, so only the monsters' turn runs. The manual's space bar is the same command; how
/// the key reader maps the space bar to <c>P</c> is the host's (the main loop stores the last key in <c>[5d]</c> and tests it for <c>0x20</c> at <c>0939-093c</c>). Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public static class PassCommand
{
    /// <summary>The text at <c>3dbf</c>.</summary>
    public const string Text = "PASS";

    /// <summary>Runs the command: no game state changes.</summary>
    public static CommandResult Run() => new(Text, CommandEnd.Completed);
}
