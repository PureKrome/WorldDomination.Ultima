namespace WorldDomination.Ultima.One.Application;

internal sealed class OutAssetReader(string path)
{
    // Assets use a bounded prefix. PlayerSlotStorage handles exact save reads separately.
    public byte[] ReadAsset(string fileName, int length)
    {
        try
        {
            return ReadPrefix(Path.Combine(path, fileName), length);
        }
        catch (FileNotFoundException)
        {
            var matches = Directory.EnumerateFiles(path)
                .Where(file => string.Equals(Path.GetFileName(file), fileName, StringComparison.OrdinalIgnoreCase))
                .Take(2).ToArray();
            return matches.Length switch
            {
                0 => throw new FileNotFoundException($"{fileName}: file not found.", fileName),
                1 => ReadPrefix(matches[0], length),
                _ => throw new InvalidDataException($"{fileName}: ambiguous file name.")
            };
        }
    }

    private static byte[] ReadPrefix(string path, int length)
    {
        using var stream = File.OpenRead(path);
        var bytes = new byte[length];
        int count = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        return count == bytes.Length ? bytes : bytes[..count];
    }
}
