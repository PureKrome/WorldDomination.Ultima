namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterSlotEditorTests;

public abstract class CharacterSlotEditorTestsBase : IDisposable
{
    internal const string SidecarJson = """
        {
          "schemaVersion": 1,
          "identity": { "name": "QA Walker", "seed": 4660 },
          "questHistory": [ { "castle": 2, "reward": "gem", "value": 0, "turns": 66051 } ],
          "futureFeature": { "kept": true }
        }
        """;

    protected readonly DirectoryInfo _scratch = ScratchFolder.Create("u1-char-edit-");

    public void Dispose() => _scratch.Delete(recursive: true);

    internal static PlayerSlotStorage Storage(DirectoryInfo scratch, string name)
    {
        string install = Directory.CreateDirectory(Path.Combine(scratch.FullName, name, "Install")).FullName;
        string saves = Directory.CreateDirectory(Path.Combine(scratch.FullName, name, "Saves")).FullName;
        return new PlayerSlotStorage(saves, install);
    }

    internal static byte[] Character()
    {
        byte[] record = PlayerRecordFixture.Create();
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0x18), 30);
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0x24), 100);
        BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(0x62), 2);
        return record;
    }

    internal static string RecordPath(PlayerSlotStorage storage, int slot) => Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot));
}
