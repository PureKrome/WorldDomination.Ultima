namespace WorldDomination.Ultima.One.DomainTests.Saves.SlotCharacterTests;

public abstract class SlotSummaryTestsBase : IDisposable
{
    protected readonly DirectoryInfo _root = ScratchFolder.Create("u1-summary-");

    protected string Active => Path.Combine(_root.FullName, "Saves");

    protected string Install => Path.Combine(_root.FullName, "Install");

    public void Dispose() => _root.Delete(recursive: true);

    internal static byte[] Record(string name = "Avatar")
    {
        var bytes = new byte[PlayerRecord.Size];
        Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        Set(bytes, 0x10, 1); // Elf.
        Set(bytes, 0x12, 2); // Wizard.
        Set(bytes, 0x14, 1); // Female.
        Set(bytes, 0x16, 150);
        for (int stat = 0; stat < 6; stat++)
        {
            Set(bytes, 0x18 + 2 * stat, 10 + stat);
        }

        Set(bytes, 0x24, 1234);
        Set(bytes, 0x26, 2999);
        Set(bytes, 0x28, 77);
        Set(bytes, 0x3c, 1); // Quest 1 done.
        Set(bytes, 0x3e, -1); // Quest 2 in progress.
        Set(bytes, 0x40, -1);
        Set(bytes, 0x4e, 2); // Green gem.
        Set(bytes, 0x54, -1); // Skin, never listed.
        Set(bytes, 0x56, 1); // Leather armor.
        Set(bytes, 0x60, -1); // Hands, never listed.
        Set(bytes, 0x62, 1); // Dagger.
        Set(bytes, 0x66, 3); // Axe.
        Set(bytes, 0x80, -1); // Prayer, never listed.
        Set(bytes, 0x82, 5); // Open.
        return bytes;
    }

    internal static void Set(byte[] bytes, int offset, int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    protected PlayerSlotStorage Open()
    {
        Directory.CreateDirectory(Install);
        Directory.CreateDirectory(Active);
        return new PlayerSlotStorage(Active, Install);
    }
}
