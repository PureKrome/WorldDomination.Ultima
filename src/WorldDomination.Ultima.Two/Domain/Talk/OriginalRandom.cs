namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>
/// <c>random_byte</c> (<c>5217-523b</c>) over the six state bytes <c>DS:023f-0244</c>: the new byte is <c>[240] + [243] + [244] + 1</c> (the first add takes a carry
/// in, each later add the carry of the one before; the final carry is dropped), it is stored in <c>[23f]</c> before the shift, so <c>[240]</c> receives the new byte too, every other byte moves up one address and the old
/// <c>[244]</c> is lost. The game seeds the six bytes from the BIOS tick at start (<c>0112-012c</c>); the seed is the caller's.
/// </summary>
public sealed class OriginalRandom : IRandomByte
{
    /// <summary>The number of state bytes, <c>[23f]-[244]</c>.</summary>
    public const int StateLength = 6;

    private const int SecondByte = 1;
    private const int FifthByte = 4;
    private const int SixthByte = 5;
    private const int ByteModulus = 0x100;

    private readonly byte[] _state = new byte[StateLength];

    /// <summary>Creates the generator from the six state bytes (<c>[23f]</c> first).</summary>
    public OriginalRandom(ReadOnlySpan<byte> state)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(state.Length, StateLength);
        state.CopyTo(_state);
    }

    /// <inheritdoc />
    public byte Next()
    {
        int sum = _state[SecondByte] + _state[FifthByte] + 1;
        int carry = sum / ByteModulus;
        sum = (sum % ByteModulus) + _state[SixthByte] + carry;
        byte value = (byte)sum;

        // 5225 stores the new byte in [23f] first; the shift then copies [23f] up to [240] as well (522b-5234), so the old [23f] is lost.
        _state[0] = value;
        for (int i = StateLength - 1; i > 0; i--)
        {
            _state[i] = _state[i - 1];
        }

        return value;
    }
}
