namespace WorldDomination.Ultima.One.Presentation.Frames;

/// <summary>Converts the composer's 0xRRGGBB pixels to the byte order a GPU texture wants.</summary>
public static class FrameUpload
{
    /// <summary>Writes each pixel as little-endian R, G, B, A bytes (one int per pixel) with full opacity.</summary>
    /// <param name="source">The 0xRRGGBB pixels.</param>
    /// <param name="destination">Room for as many ints as <paramref name="source"/> has.</param>
    public static void ToRgba(ReadOnlySpan<int> source, Span<int> destination)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, source.Length);
        for (int i = 0; i < source.Length; i++)
        {
            int rgb = source[i];
            destination[i] = unchecked((int)0xff000000) | ((rgb & 0xff) << 16) | (rgb & 0xff00) | ((rgb >> 16) & 0xff);
        }
    }
}
