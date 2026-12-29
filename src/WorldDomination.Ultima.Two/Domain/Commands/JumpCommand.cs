namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// The <c>J</c>ump command (<c>cmd_J_jump</c>, <c>37dc-37f0</c>): it prints <c>JUMP...WHEE...</c> and jumps to <c>0a33</c>; it reads nothing and changes nothing. Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public static class JumpCommand
{
    /// <summary>The text at <c>37df</c>.</summary>
    public const string Text = "JUMP...WHEE...";

    /// <summary>Runs the command: no game state changes.</summary>
    public static CommandResult Run() => new(Text, CommandEnd.Completed);
}
