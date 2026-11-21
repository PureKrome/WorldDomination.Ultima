using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Application;

internal sealed class SaveDirectory(string path)
{
    // DOS names are case-insensitive. Prefer the canonical name, then accept a
    // single case-insensitive match on case-sensitive directories.
    public SaveSlot ReadSlot(int slot)
    {
        string fileName = $"PLAYER{(char)('0' + slot)}.U1";
        try
        {
            try
            {
                return ReadFile(Path.Combine(path, fileName));
            }
            catch (FileNotFoundException)
            {
                var matches = Directory.EnumerateFiles(path)
                    .Where(file => string.Equals(Path.GetFileName(file), fileName, StringComparison.OrdinalIgnoreCase))
                    .Take(2).ToArray();
                return matches.Length switch
                {
                    0 => default,
                    1 => ReadFile(matches[0]),
                    _ => new(null, "Ambiguous save name")
                };
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(null, "Cannot read save");
        }
    }

    private static SaveSlot ReadFile(string path)
    {
        using var stream = File.OpenRead(path);
        Span<byte> record = stackalloc byte[SaveSlot.RecordSize + 1];
        int count = stream.ReadAtLeast(record, record.Length, throwOnEndOfStream: false);
        return SaveSlot.Read(record[..count]);
    }
}
