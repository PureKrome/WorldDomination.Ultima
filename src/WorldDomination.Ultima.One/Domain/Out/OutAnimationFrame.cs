namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>The four status panel values (rows 21 to 24 at column 36) as DOS last drew them with <c>bc8f</c>, <c>bcfa</c>, <c>bd65</c> and <c>bdb0</c>.</summary>
internal readonly record struct OutStatus(int HitPoints, int Food, int Experience, int Coins)
{
    internal int[] ToArray() => [HitPoints, Food, Experience, Coins];
}

/// <summary>
/// One still of an overworld attack animation, as DOS has it on screen after an <c>a5b4</c> tile draw while it waits:
/// the 19 × 9 view tiles (row-major), the number of INT 1Ch timer ticks it stays there, the message lines already
/// finished and the unfinished row 24 text (<c>a043</c> prints without ending the line), and the status panel values
/// drawn so far (the redraws happen at fixed points, not when the record changes).
/// </summary>
internal sealed record OutAnimationFrame(
    byte[] Tiles,
    int Ticks,
    IReadOnlyList<string> Lines,
    string Open,
    OutStatus Status);
