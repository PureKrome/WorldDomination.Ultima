namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>An opaque snapshot of a PLAYERn.U1 or inuse.u1 record (docs/ultima1/formats.md).</summary>
public sealed class PlayerRecord
{
    public const int Size = 820;
    private readonly byte[] _bytes;

    /// <summary>Copies exactly one record. Field contents are deliberately not validated.</summary>
    public PlayerRecord(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != Size)
        {
            throw new ArgumentException($"A player record must contain exactly {Size} bytes.", nameof(bytes));
        }

        _bytes = bytes.ToArray();
    }

    public ReadOnlySpan<byte> Bytes => _bytes;
}
