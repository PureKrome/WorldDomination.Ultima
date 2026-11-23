namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// One still of an overworld attack animation: the 19 × 9 view tiles DOS has on screen (row-major) after a
/// <c>a5b4</c> tile draw, and the number of INT 1Ch timer ticks it stays there before the next draw.
/// </summary>
internal sealed record OutAnimationFrame(byte[] Tiles, int Ticks);
