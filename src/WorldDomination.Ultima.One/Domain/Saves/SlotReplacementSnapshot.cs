using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>The occupant displayed for replacement approval, including unreadable-as-a-record but readable files.</summary>
public sealed class SlotReplacementSnapshot
{
    internal SlotReplacementSnapshot(int slot, SaveSlot entry, string directory, string fileName, string fingerprint)
    {
        Slot = slot;
        Entry = entry;
        Directory = directory;
        FileName = fileName;
        Fingerprint = fingerprint;
    }

    public int Slot { get; }
    public SaveSlot Entry { get; }
    internal string Directory { get; }
    internal string FileName { get; }
    internal string Fingerprint { get; }
}
