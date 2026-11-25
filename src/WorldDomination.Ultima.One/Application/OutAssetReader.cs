using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Application;

internal sealed class OutAssetReader(string path, IGameFileResolver? resolver = null)
{
    private readonly IGameFileResolver _resolver = resolver ?? GameFileResolver.Default;

    // Assets use a bounded prefix. PlayerSlotStorage handles exact save reads separately.
    public byte[] ReadAsset(string fileName, int length)
    {
        string file = _resolver.Find(path, fileName) ?? throw new FileNotFoundException($"{fileName}: file not found.", fileName);
        using var stream = File.OpenRead(file);
        var bytes = new byte[length];
        int count = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        return count == bytes.Length ? bytes : bytes[..count];
    }
}
