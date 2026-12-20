namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>The source of <c>random_byte</c> (<c>5217</c>): one byte per call.</summary>
public interface IRandomByte
{
    /// <summary>The next byte.</summary>
    byte Next();
}
