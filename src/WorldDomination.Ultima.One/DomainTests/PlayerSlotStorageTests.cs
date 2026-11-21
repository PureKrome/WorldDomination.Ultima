using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class PlayerSlotStorageTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("u1-slots-");
    private string Root => ResolveTestPath(_root);
    private string Active => Path.Combine(Root, "Saves");
    private string Install => Path.Combine(Root, "Install");

    [Fact]
    public void ReadSlot_MissingActiveDirectory_IgnoresInstallAndDoesNotCreateDirectory()
    {
        var storage = Open();
        string installedSlot = Path.Combine(Install, "PLAYER1.U1");
        File.WriteAllBytes(installedSlot, Bytes('I'));

        Assert.Null(storage.ReadSlot(1, out var record).Name);
        Assert.Null(storage.ReadSlot(1).Problem);
        Assert.Null(record);
        Assert.False(Directory.Exists(Active));
        Assert.Equal(Bytes('I'), File.ReadAllBytes(installedSlot));
    }

    [Fact]
    public void ReadSlot_ManualLowercaseCopy_ReturnsValidatedOpaqueRecordOnlyFromActiveDirectory()
    {
        var storage = Open();
        Directory.CreateDirectory(Active);
        string source = Path.Combine(Root, "external.U1");
        byte[] bytes = Bytes('M');
        File.WriteAllBytes(source, bytes);
        File.Copy(source, Path.Combine(Active, "player3.u1"));
        File.WriteAllBytes(Path.Combine(Active, "inuse.u1"), Bytes('X'));
        File.WriteAllBytes(Path.Combine(Active, "PLAYER4.U1.bak"), Bytes('X'));

        Assert.Equal("M", storage.ReadSlot(3, out var record).Name);
        Assert.Equal(bytes, Assert.IsType<PlayerRecord>(record).Bytes.ToArray());
        foreach (int slot in new[] { 1, 2, 4 })
            Assert.Equal(default, storage.ReadSlot(slot));
        Assert.Equal(bytes, File.ReadAllBytes(source));
    }

    [Theory]
    [InlineData(819, (byte)'M', "Invalid save size")]
    [InlineData(821, (byte)'M', "Invalid save size")]
    [InlineData(820, (byte)0, "Invalid name")]
    public void ReadSlot_MalformedCopy_DoesNotHandOffRecord(int length, byte first, string problem)
    {
        var storage = Open();
        Directory.CreateDirectory(Active);
        var bytes = new byte[length];
        bytes[0] = first;
        File.WriteAllBytes(Path.Combine(Active, "PLAYER1.U1"), bytes);

        Assert.Equal(problem, storage.ReadSlot(1, out var record).Problem);
        Assert.Null(record);
        Assert.Throws<IOException>(() => storage.WriteSlot(1, new PlayerRecord(Bytes('A')), SlotWriteDisposition.CreateNew));
    }

    [Fact]
    public void WriteSlot_CreateNew_OnlyCreatesRequestedSlotAndPreservesAllBytes()
    {
        var storage = Open();
        byte[] bytes = Bytes('A');
        storage.WriteSlot(4, new PlayerRecord(bytes), SlotWriteDisposition.CreateNew);

        Assert.Equal("PLAYER4.U1", Path.GetFileName(Assert.Single(Directory.GetFileSystemEntries(Active))));
        Assert.Equal("A", storage.ReadSlot(4, out var record).Name);
        Assert.Equal(bytes, Assert.IsType<PlayerRecord>(record).Bytes.ToArray());
        Assert.Empty(Directory.GetFileSystemEntries(Install));
    }

    [Theory]
    [InlineData("PLAYER2.U1")]
    [InlineData("player2.u1")]
    public void WriteSlot_CreateNewAfterRosterObservation_DoesNotOverwriteNewOccupant(string arrivedName)
    {
        var storage = Open();
        Assert.Equal(default, storage.ReadSlot(2));
        Directory.CreateDirectory(Active);
        string arrived = Path.Combine(Active, arrivedName);
        File.WriteAllBytes(arrived, Bytes('B'));

        Assert.Throws<IOException>(() => storage.WriteSlot(2, new PlayerRecord(Bytes('A')), SlotWriteDisposition.CreateNew));
        Assert.Equal(arrived, Assert.Single(Directory.GetFileSystemEntries(Active)));
        Assert.Equal(Bytes('B'), File.ReadAllBytes(arrived));
    }

    [Fact]
    public void WriteSlot_ConfirmedReplacementOfMissingSlot_DoesNotCreateDirectoryOrSlot()
    {
        var storage = Open();

        Assert.Throws<IOException>(() =>
            storage.WriteSlot(2, new PlayerRecord(Bytes('A')), SlotWriteDisposition.ReplaceConfirmed));
        Assert.False(Directory.Exists(Active));
    }

    [Fact]
    public void WriteSlot_ConfirmedReplacement_KeepsExactlyOnePreviousVersionAndRespectsCase()
    {
        var storage = Open();
        Directory.CreateDirectory(Active);
        string slot = Path.Combine(Active, "player1.u1");
        string backup = Path.Combine(Active, "player1.u1.BAK");
        string other = Path.Combine(Active, "PLAYER2.U1");
        File.WriteAllBytes(slot, Bytes('A'));
        File.WriteAllBytes(backup, Bytes('Z'));
        File.WriteAllBytes(other, Bytes('X'));

        storage.WriteSlot(1, new PlayerRecord(Bytes('B')), SlotWriteDisposition.ReplaceConfirmed);
        Assert.Equal(Bytes('A'), File.ReadAllBytes(backup));
        storage.WriteSlot(1, new PlayerRecord(Bytes('C')), SlotWriteDisposition.ReplaceConfirmed);

        Assert.Equal(Bytes('C'), File.ReadAllBytes(slot));
        Assert.Equal(Bytes('B'), File.ReadAllBytes(backup));
        Assert.Equal(Bytes('X'), File.ReadAllBytes(other));
        Assert.Equal(3, Directory.GetFileSystemEntries(Active).Length);
    }

    [Fact]
    public void WriteSlot_UnsafeBackupTarget_PreservesSlotAndCleansUpTemporaryFiles()
    {
        var storage = Open();
        string slot = Path.Combine(Active, "PLAYER1.U1");
        string blocked = slot + ".bak";
        Directory.CreateDirectory(blocked);
        File.WriteAllBytes(slot, Bytes('A'));

        Assert.Throws<IOException>(() =>
            storage.WriteSlot(1, new PlayerRecord(Bytes('B')), SlotWriteDisposition.ReplaceConfirmed));
        Assert.Equal(Bytes('A'), File.ReadAllBytes(slot));
        Assert.Empty(Directory.GetFileSystemEntries(blocked));
        Assert.Equal(2, Directory.GetFileSystemEntries(Active).Length);
    }

    [Fact]
    public void WriteSlot_WindowsFinalRenameDenied_ReportsFailureAndPreservesOldSlot()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows file sharing is required to deny only the final rename.");
        var storage = Open();
        storage.WriteSlot(1, new PlayerRecord(Bytes('A')), SlotWriteDisposition.CreateNew);
        string slot = Path.Combine(Active, "PLAYER1.U1");

        using (File.Open(slot, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var problem = Record.Exception(() =>
                storage.WriteSlot(1, new PlayerRecord(Bytes('B')), SlotWriteDisposition.ReplaceConfirmed));
            Assert.True(problem is IOException or UnauthorizedAccessException);
        }

        Assert.Equal(Bytes('A'), File.ReadAllBytes(slot));
        // The old record was staged as backup before the OS denied replacing the slot.
        Assert.Equal(Bytes('A'), File.ReadAllBytes(slot + ".bak"));
        Assert.Equal(2, Directory.GetFileSystemEntries(Active).Length);
    }

    [Fact]
    public void Constructor_InstallAndNestedActivePaths_RejectsBeforeMakingDirectories()
    {
        Directory.CreateDirectory(Install);
        string nested = Path.Combine(Install, "missing", "Saves");

        Assert.Throws<IOException>(() => new PlayerSlotStorage(Install + Path.DirectorySeparatorChar, Install));
        Assert.Throws<IOException>(() =>
            new PlayerSlotStorage(Path.Combine(Root, "Saves", "..", "Install", "missing", "Saves"), Install));
        Assert.False(Directory.Exists(nested));
        var sibling = new PlayerSlotStorage(Install + "-sibling", Install);
        Assert.Equal(Install + "-sibling", sibling.ActiveDirectory);
    }

    [Fact]
    public void WriteSlot_ActivePathTurnsIntoAFile_ReportsFailureWithoutFallback()
    {
        var storage = Open();
        File.WriteAllBytes(Active, [7]);

        Assert.NotNull(storage.ReadSlot(1).Problem);
        Assert.Throws<IOException>(() => storage.WriteSlot(1, new PlayerRecord(Bytes('B')), SlotWriteDisposition.CreateNew));
        Assert.Equal(new byte[] { 7 }, File.ReadAllBytes(Active));
        Assert.Empty(Directory.GetFileSystemEntries(Install));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteSlot_AmbiguousCaseMatches_FailsWithoutChoosingEitherSpelling(bool backup)
    {
        var storage = Open();
        Directory.CreateDirectory(Active);
        string slot = Path.Combine(Active, "PLAYER1.U1");
        string first = backup ? slot + ".bak" : slot;
        string second = Path.Combine(Active, backup ? "player1.u1.BAK" : "player1.u1");
        File.WriteAllBytes(first, Bytes('A'));
        Assert.SkipWhen(File.Exists(second), "This filesystem does not support distinct case-only names.");
        File.WriteAllBytes(second, Bytes('B'));
        if (backup)
            File.WriteAllBytes(slot, Bytes('C'));
        else
            Assert.Contains("Ambiguous", storage.ReadSlot(1).Problem);

        Assert.Throws<IOException>(() =>
            storage.WriteSlot(1, new PlayerRecord(Bytes('X')), SlotWriteDisposition.ReplaceConfirmed));
        Assert.Equal(Bytes('A'), File.ReadAllBytes(first));
        Assert.Equal(Bytes('B'), File.ReadAllBytes(second));
        if (backup)
            Assert.Equal(Bytes('C'), File.ReadAllBytes(slot));
        Assert.Empty(Directory.GetFiles(Active, "*.tmp"));
    }

    [Fact]
    public void Constructor_InstallDirectoryAlias_ProtectsItsActualTargetAndRefusesActiveLinks()
    {
        Directory.CreateDirectory(Install);
        string alias = Path.Combine(Root, "Alias");
        MakeLink(alias, Install, directory: true);

        Assert.Throws<IOException>(() => new PlayerSlotStorage(Path.Combine(Install, "Saves"), alias));
        Assert.Throws<IOException>(() => new PlayerSlotStorage(Path.Combine(alias, "Saves"), Install));
        Assert.Empty(Directory.GetFileSystemEntries(Install));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteSlot_SlotOrBackupReparsePoint_RefusesToFollowIt(bool backup)
    {
        var storage = Open();
        Directory.CreateDirectory(Active);
        string original = Path.Combine(Install, "PLAYER1.U1");
        string slot = Path.Combine(Active, "PLAYER1.U1");
        File.WriteAllBytes(original, Bytes('I'));
        MakeLink(backup ? slot + ".bak" : slot, original, directory: false);
        if (backup)
            File.WriteAllBytes(slot, Bytes('A'));
        else
            Assert.NotNull(storage.ReadSlot(1).Problem);

        Assert.Throws<IOException>(() =>
            storage.WriteSlot(1, new PlayerRecord(Bytes('B')), SlotWriteDisposition.ReplaceConfirmed));
        Assert.Equal(Bytes('I'), File.ReadAllBytes(original));
        if (backup)
            Assert.Equal(Bytes('A'), File.ReadAllBytes(slot));
        Assert.Empty(Directory.GetFiles(Active, "*.tmp"));
    }

    public void Dispose() => _root.Delete(recursive: true);

    private PlayerSlotStorage Open()
    {
        Directory.CreateDirectory(Install);
        return new PlayerSlotStorage(Active, Install);
    }

    private static string ResolveTestPath(DirectoryInfo info)
    {
        // The OS temp root may itself use an alias (e.g. /var on macOS); only the
        // paths explicitly under test should have links in their ancestry.
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
            return ResolveTestPath(target);
        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    private static void MakeLink(string path, string target, bool directory)
    {
        try
        {
            if (directory)
                Directory.CreateSymbolicLink(path, target);
            else
                File.CreateSymbolicLink(path, target);
        }
        catch (IOException ex) when (OperatingSystem.IsWindows() && (ex.HResult & 0xffff) == 1314)
        {
            Assert.Skip("Windows did not grant the symbolic link privilege.");
        }
    }

    private static byte[] Bytes(char name)
    {
        var bytes = new byte[820];
        bytes[0] = (byte)name;
        bytes[0x7f] = 0xdd;
        bytes[^1] = (byte)name;
        return bytes;
    }
}
