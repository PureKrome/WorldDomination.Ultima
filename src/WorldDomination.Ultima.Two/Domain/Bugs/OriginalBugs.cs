namespace WorldDomination.Ultima.Two.Domain.Bugs;

/// <summary>
/// One switch per original <c>ULTIMAII.EXE</c> bug that is ported faithfully by default and can be fixed by choice (U2-01 in docs/decisions.md). Every switch
/// defaults to false: the original behaviour. Bugs that crash or hang the game have no switch because they are always fixed, and reads outside a table that would
/// expose EXE code or other buffers are always refused; both classes are listed in docs/bugs_and_differences.md. The settings UI that sets these belongs to a later
/// U2 host project.
/// </summary>
public sealed record OriginalBugs
{
    /// <summary>The original behaviour for every switch.</summary>
    public static OriginalBugs Faithful { get; } = new();

    /// <summary>
    /// Bugs row 8 (<c>5929</c>): when true, a wrong key at the TYPE step only waits again; when false, it also subtracts <c>'1'</c> from the race byte again
    /// (<c>5879</c>), shifting the saved race by 0x31 per wrong key.
    /// </summary>
    public bool FixRaceShift { get; init; }

    /// <summary>
    /// Bugs row 9 (<c>5995</c>): when true, Backspace in the name clears name byte 0 too; when false, byte 0 keeps the first letter of the earlier attempt.
    /// </summary>
    public bool FixNameFirstByte { get; init; }
}
