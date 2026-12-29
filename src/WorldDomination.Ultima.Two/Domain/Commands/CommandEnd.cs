namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>
/// How a command handler left. Every handler jumps to <c>0a33</c> (a new line, the counters cleared, then the monsters' turn); a refusal first goes through <c>0a30</c>, which sounds the
/// beep (<c>5c95</c>) and falls into <c>0a33</c>. So the turn runs after every command; the difference is only the beep. Evidence: docs/ultima2/exe/ULTIMAII-commands.md.
/// </summary>
public enum CommandEnd
{
    /// <summary>The handler ended through <c>0a33</c>: no beep.</summary>
    Completed,

    /// <summary>The handler ended through <c>0a30</c>: the beep sounds first.</summary>
    Beeped,

    /// <summary>
    /// The command had to read a map cell outside the 0x1000 map bytes (<c>50b3</c> with x or y above 63). The original reads whatever follows the buffer; the port refuses the read for good
    /// (docs/ultima2/bugs_and_differences.md D16) and the command does nothing.
    /// </summary>
    OutsideMap
}
