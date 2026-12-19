using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

/// <summary>A game-file store over a dictionary, so the world tests need no real files. Names are case-insensitive, as DOS names are.</summary>
internal sealed class InMemoryGameFileStore : IGameFileStore
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, byte[]> Files => _files;

    public void Add(string name, byte[] bytes) => _files[name] = bytes;

    public void Remove(string name) => _files.Remove(name);

    public byte[]? ReadHead(string fileName, int length) =>
        _files.TryGetValue(fileName, out var bytes) && bytes.Length >= length ? bytes[..length] : null;

    public bool WriteHead(string fileName, ReadOnlySpan<byte> head)
    {
        if (!_files.TryGetValue(fileName, out var bytes))
        {
            return false;
        }

        var updated = new byte[Math.Max(bytes.Length, head.Length)];
        bytes.CopyTo(updated, 0);
        head.CopyTo(updated);
        _files[fileName] = updated;
        return true;
    }
}
