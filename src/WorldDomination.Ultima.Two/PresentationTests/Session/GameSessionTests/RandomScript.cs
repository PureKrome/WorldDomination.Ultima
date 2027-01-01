namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

/// <summary>A random source that returns the given bytes in turn and then the last one for ever.</summary>
internal sealed class RandomScript(params byte[] values) : WorldDomination.Ultima.Two.Domain.Talk.IRandomByte
{
    private int _next;

    public byte Next() => values[Math.Min(_next++, values.Length - 1)];
}
