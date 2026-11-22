namespace WorldDomination.Ultima.One.Application;

internal sealed class OutAssetReader(string path)
{
    // Preserve #30's bounded asset reads and case-insensitive fallback.
    public byte[] ReadFile(string fileName, int expectedSize)
    {
        try
        {
            return ReadBytes(Path.Combine(path, fileName), expectedSize);
        }
        catch (FileNotFoundException)
        {
            var matches = Directory.EnumerateFiles(path)
                .Where(file => string.Equals(Path.GetFileName(file), fileName, StringComparison.OrdinalIgnoreCase))
                .Take(2).ToArray();
            return matches.Length switch
            {
                0 => throw new FileNotFoundException($"{fileName}: file not found.", fileName),
                1 => ReadBytes(matches[0], expectedSize),
                _ => throw new InvalidDataException($"{fileName}: ambiguous file name.")
            };
        }
    }

    private static byte[] ReadBytes(string path, int expectedSize)
    {
        using var stream = File.OpenRead(path);
        // One extra byte is enough for the Domain codec to identify oversized input.
        var bytes = new byte[expectedSize + 1];
        int count = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        return count == bytes.Length ? bytes : bytes[..count];
    }
}
