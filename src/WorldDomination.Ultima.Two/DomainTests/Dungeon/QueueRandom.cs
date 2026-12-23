using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

/// <summary>Gives the queued bytes, then 0xff.</summary>
internal sealed class QueueRandom(params byte[] bytes) : IRandomByte
{
    private int _next;

    public int Calls => _next;

    public byte Next()
    {
        byte value = _next < bytes.Length ? bytes[_next] : (byte)0xff;
        _next++;
        return value;
    }
}
