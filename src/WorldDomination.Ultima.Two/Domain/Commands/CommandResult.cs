namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// What a command printed and how it ended. <see cref="Text"/> starts with the command word the handler echoes (<c>CALL 4fdf</c> at its first address), and a new line is <c>\n</c>
/// (the original's carriage return). The new line <c>0a33</c> prints at the end is not part of the text. The sounds, the screen and the monsters' turn are the host's.
/// </summary>
public record CommandResult(string Text, CommandEnd End);
