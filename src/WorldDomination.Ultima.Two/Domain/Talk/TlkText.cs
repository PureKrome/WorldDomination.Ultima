using System.Text;

namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>
/// String <c>n</c> of a <c>TLK</c> block (<c>154e-1580</c>): the block starts with a NUL and the n-th string is the one after the n-th NUL. The original scans on past the
/// 0x100 bytes for <c>n</c> = 0 (the counter wraps) or when the strings run out, which would print other bytes of the program; the port refuses those (D18).
/// </summary>
public static class TlkText
{
    private const byte Terminator = 0;
    private const int CharacterMask = 0x7f;
    private const byte CarriageReturn = 0x0d;
    private const byte LineFeed = 0x0a;

    /// <summary>Reads string <paramref name="number"/> (1 is the first); false when it is not inside the block or has no terminator inside it.</summary>
    public static bool TryGet(ReadOnlySpan<byte> block, int number, out string text)
    {
        text = string.Empty;
        if (number < 1)
        {
            return false;
        }

        int position = 0;
        for (int remaining = number; remaining > 0; remaining--)
        {
            int next = block[position..].IndexOf(Terminator);
            if (next < 0)
            {
                return false;
            }

            position += next + 1;
        }

        int length = block[position..].IndexOf(Terminator);
        if (length < 0)
        {
            return false;
        }

        text = Decode(block.Slice(position, length));
        return true;
    }

    /// <summary>The characters <c>5003</c> shows: each byte masked with <c>0x7f</c>; <c>0x0d</c> and <c>0x0a</c> are a new line.</summary>
    internal static string Decode(ReadOnlySpan<byte> bytes)
    {
        var builder = new StringBuilder(bytes.Length);
        foreach (byte value in bytes)
        {
            byte character = (byte)(value & CharacterMask);
            builder.Append(character is CarriageReturn or LineFeed ? '\n' : (char)character);
        }

        return builder.ToString();
    }
}
