namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

// Rolls 0xff (nothing happens, every strike misses) until armed, then the given bytes and 0xff again.
internal sealed class ArmedRandom : WorldDomination.Ultima.Two.Domain.Talk.IRandomByte
{
    private readonly Queue<byte> _rolls = new();

    public void Arm(params byte[] rolls)
    {
        foreach (byte roll in rolls)
        {
            _rolls.Enqueue(roll);
        }
    }

    public byte Next() => _rolls.TryDequeue(out byte roll) ? roll : (byte)0xff;
}
