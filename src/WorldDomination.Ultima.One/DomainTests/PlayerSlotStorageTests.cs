using WorldDomination.Ultima.One.Domain.Gen;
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
        // Arrange.
        var storage = Open();
        string installedSlot = Path.Combine(Install, "PLAYER1.U1");
        File.WriteAllBytes(installedSlot, Bytes('I'));

        // Act.
        string? name = storage.ReadSlot(1, out var record).Name;
        string? problem = storage.ReadSlot(1).Problem;
        bool activeExists = Directory.Exists(Active);
        byte[] installed = File.ReadAllBytes(installedSlot);

        // Assert.
        name.ShouldBeNull();
        problem.ShouldBeNull();
        record.ShouldBeNull();
        activeExists.ShouldBeFalse();
        installed.ShouldBe(Bytes('I'));
    }

    [Fact]
    public void ReadSlot_ManualLowercaseCopy_ReturnsValidatedOpaqueRecordOnlyFromActiveDirectory()
    {
        // Arrange.
        var storage = Open();
        Directory.CreateDirectory(Active);
        string source = Path.Combine(Root, "external.U1");
        byte[] bytes = Bytes('M');
        File.WriteAllBytes(source, bytes);
        File.Copy(source, Path.Combine(Active, "player3.u1"));
        File.WriteAllBytes(Path.Combine(Active, "inuse.u1"), Bytes('X'));
        File.WriteAllBytes(Path.Combine(Active, "PLAYER4.U1.bak"), Bytes('X'));

        // Act.
        string? name = storage.ReadSlot(3, out var record).Name;
        var otherSlots = new List<SaveSlot>();
        foreach (int slot in new[] { 1, 2, 4 })
        {
            otherSlots.Add(storage.ReadSlot(slot));
        }

        byte[] sourceAfter = File.ReadAllBytes(source);

        // Assert.
        name.ShouldBe("M");
        record.ShouldBeOfType<PlayerRecord>().Bytes.ToArray().ShouldBe(bytes);
        otherSlots.ShouldAllBe(slot => slot.Equals(default(SaveSlot)));
        sourceAfter.ShouldBe(bytes);
    }

    [Theory]
    [InlineData(819, (byte)'M', "Invalid save size")]
    [InlineData(821, (byte)'M', "Invalid save size")]
    [InlineData(820, (byte)0, "Invalid name")]
    public void ReadSlot_MalformedCopy_DoesNotHandOffRecord(int length, byte first, string problem)
    {
        // Arrange.
        var storage = Open();
        Directory.CreateDirectory(Active);
        var bytes = new byte[length];
        bytes[0] = first;
        File.WriteAllBytes(Path.Combine(Active, "PLAYER1.U1"), bytes);

        // Act.
        string? actualProblem = storage.ReadSlot(1, out var record).Problem;
        var exception = Record.Exception(() =>
            storage.WriteSlot(1, new PlayerRecord(Bytes('A')), SlotWriteDisposition.CreateNew));

        // Assert.
        actualProblem.ShouldBe(problem);
        record.ShouldBeNull();
        exception.ShouldBeOfType<IOException>();
    }

    [Fact]
    public void WriteSlot_CreateNew_OnlyCreatesRequestedSlotAndPreservesAllBytes()
    {
        // Arrange.
        var storage = Open();
        byte[] bytes = Bytes('A');

        // Act.
        storage.WriteSlot(4, new PlayerRecord(bytes), SlotWriteDisposition.CreateNew);
        string[] activeEntries = Directory.GetFileSystemEntries(Active);
        string? name = storage.ReadSlot(4, out var record).Name;
        string[] installEntries = Directory.GetFileSystemEntries(Install);

        // Assert.
        // The record and its new, empty sidecar (#160).
        activeEntries.Select(Path.GetFileName).Order(StringComparer.Ordinal).ShouldBe(["PLAYER4.U1", "PLAYER4.U1.json"]);
        name.ShouldBe("A");
        record.ShouldBeOfType<PlayerRecord>().Bytes.ToArray().ShouldBe(bytes);
        installEntries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("PLAYER2.U1")]
    [InlineData("player2.u1")]
    public void WriteSlot_CreateNewAfterRosterObservation_DoesNotOverwriteNewOccupant(string arrivedName)
    {
        // Arrange.
        var storage = Open();
        var observed = storage.ReadSlot(2);
        Directory.CreateDirectory(Active);
        string arrived = Path.Combine(Active, arrivedName);
        File.WriteAllBytes(arrived, Bytes('B'));

        // Act.
        var exception = Record.Exception(() =>
            storage.WriteSlot(2, new PlayerRecord(Bytes('A')), SlotWriteDisposition.CreateNew));
        string[] entries = Directory.GetFileSystemEntries(Active);
        byte[] arrivedBytes = File.ReadAllBytes(arrived);

        // Assert.
        observed.ShouldBe(default(SaveSlot));
        exception.ShouldBeOfType<IOException>();
        entries.ShouldHaveSingleItem().ShouldBe(arrived);
        arrivedBytes.ShouldBe(Bytes('B'));
    }

    [Fact]
    public void WriteSlot_ConfirmedReplacementOfMissingSlot_DoesNotCreateDirectoryOrSlot()
    {
        // Arrange.
        var storage = Open();

        // Act.
        var exception = Record.Exception(() =>
            storage.WriteSlot(2, new PlayerRecord(Bytes('A')), SlotWriteDisposition.ReplaceConfirmed));
        bool activeExists = Directory.Exists(Active);

        // Assert.
        exception.ShouldBeOfType<IOException>();
        activeExists.ShouldBeFalse();
    }

    [Fact]
    public void WriteSlot_ConfirmedReplacement_KeepsExactlyOnePreviousVersionAndRespectsCase()
    {
        // Arrange.
        var storage = Open();
        Directory.CreateDirectory(Active);
        string slot = Path.Combine(Active, "player1.u1");
        string backup = Path.Combine(Active, "player1.u1.BAK");
        string other = Path.Combine(Active, "PLAYER2.U1");
        File.WriteAllBytes(slot, Bytes('A'));
        File.WriteAllBytes(backup, Bytes('Z'));
        File.WriteAllBytes(other, Bytes('X'));

        // Act.
        Replace(storage, 'B');
        byte[] backupAfterFirst = File.ReadAllBytes(backup);
        Replace(storage, 'C');
        byte[] slotAfterSecond = File.ReadAllBytes(slot);
        byte[] backupAfterSecond = File.ReadAllBytes(backup);
        byte[] otherAfter = File.ReadAllBytes(other);
        int entryCount = Directory.GetFileSystemEntries(Active).Length;

        // Assert.
        backupAfterFirst.ShouldBe(Bytes('A'));
        slotAfterSecond.ShouldBe(Bytes('C'));
        backupAfterSecond.ShouldBe(Bytes('B'));
        otherAfter.ShouldBe(Bytes('X'));
        entryCount.ShouldBe(5); // Slot, its .bak, the other slot, and the slot's sidecar with its .bak (#160).
    }

    [Fact]
    public void WriteSlot_UnsafeBackupTarget_PreservesSlotAndCleansUpTemporaryFiles()
    {
        // Arrange.
        var storage = Open();
        string slot = Path.Combine(Active, "PLAYER1.U1");
        string blocked = slot + ".bak";
        Directory.CreateDirectory(blocked);
        File.WriteAllBytes(slot, Bytes('A'));

        // Act.
        var exception = Record.Exception(() => Replace(storage, 'B'));
        byte[] slotAfter = File.ReadAllBytes(slot);
        string[] blockedEntries = Directory.GetFileSystemEntries(blocked);
        int entryCount = Directory.GetFileSystemEntries(Active).Length;

        // Assert.
        exception.ShouldBeOfType<IOException>();
        slotAfter.ShouldBe(Bytes('A'));
        blockedEntries.ShouldBeEmpty();
        entryCount.ShouldBe(2);
    }

    [Fact]
    public void WriteSlot_WindowsFinalRenameDenied_ReportsFailureAndPreservesOldSlot()
    {
        // Arrange.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows file sharing is required to deny only the final rename.");
        var storage = Open();
        storage.WriteSlot(1, new PlayerRecord(Bytes('A')), SlotWriteDisposition.CreateNew);
        string slot = Path.Combine(Active, "PLAYER1.U1");
        string sidecarBefore = File.ReadAllText(slot + ".json");
        Exception? problem;

        // Act.
        using (File.Open(slot, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            problem = Record.Exception(() => Replace(storage, 'B'));
        }

        byte[] slotAfter = File.ReadAllBytes(slot);
        byte[] backupAfter = File.ReadAllBytes(slot + ".bak");
        int entryCount = Directory.GetFileSystemEntries(Active).Length;

        // Assert.
        (problem is IOException or UnauthorizedAccessException).ShouldBeTrue();
        slotAfter.ShouldBe(Bytes('A'));
        // The old record was staged as backup before the OS denied replacing the slot.
        backupAfter.ShouldBe(Bytes('A'));
        // The sidecar was rolled back to its pre-write content; both files keep their .bak (#160).
        File.ReadAllText(slot + ".json").ShouldBe(sidecarBefore);
        entryCount.ShouldBe(4);
    }

    [Fact]
    public void Constructor_InstallAndNestedActivePaths_RejectsBeforeMakingDirectories()
    {
        // Arrange.
        Directory.CreateDirectory(Install);
        string nested = Path.Combine(Install, "missing", "Saves");

        // Act.
        var installException = Record.Exception(() => new PlayerSlotStorage(Install + Path.DirectorySeparatorChar, Install));
        var nestedException = Record.Exception(() =>
            new PlayerSlotStorage(Path.Combine(Root, "Saves", "..", "Install", "missing", "Saves"), Install));
        bool nestedExists = Directory.Exists(nested);
        var sibling = new PlayerSlotStorage(Install + "-sibling", Install);

        // Assert.
        installException.ShouldBeOfType<IOException>();
        nestedException.ShouldBeOfType<IOException>();
        nestedExists.ShouldBeFalse();
        sibling.ActiveDirectory.ShouldBe(Install + "-sibling");
    }

    [Fact]
    public void WriteSlot_ActivePathTurnsIntoAFile_ReportsFailureWithoutFallback()
    {
        // Arrange.
        var storage = Open();
        File.WriteAllBytes(Active, [7]);

        // Act.
        string? problem = storage.ReadSlot(1).Problem;
        var exception = Record.Exception(() =>
            storage.WriteSlot(1, new PlayerRecord(Bytes('B')), SlotWriteDisposition.CreateNew));
        byte[] activeAfter = File.ReadAllBytes(Active);
        string[] installEntries = Directory.GetFileSystemEntries(Install);

        // Assert.
        problem.ShouldNotBeNull();
        exception.ShouldBeOfType<IOException>();
        activeAfter.ShouldBe(new byte[] { 7 });
        installEntries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteSlot_AmbiguousCaseMatches_FailsWithoutChoosingEitherSpelling(bool backup)
    {
        // Arrange.
        var storage = Open();
        Directory.CreateDirectory(Active);
        string slot = Path.Combine(Active, "PLAYER1.U1");
        string first = backup ? slot + ".bak" : slot;
        string second = Path.Combine(Active, backup ? "player1.u1.BAK" : "player1.u1");
        File.WriteAllBytes(first, Bytes('A'));
        Assert.SkipWhen(File.Exists(second), "This filesystem does not support distinct case-only names.");
        File.WriteAllBytes(second, Bytes('B'));
        if (backup)
        {
            File.WriteAllBytes(slot, Bytes('C'));
        }

        // Act.
        string? readProblem = null;
        if (!backup)
        {
            readProblem = storage.ReadSlot(1).Problem;
        }

        var exception = Record.Exception(() => Replace(storage, 'X'));
        byte[] firstAfter = File.ReadAllBytes(first);
        byte[] secondAfter = File.ReadAllBytes(second);
        byte[]? slotAfter = null;
        if (backup)
        {
            slotAfter = File.ReadAllBytes(slot);
        }

        string[] tempFiles = Directory.GetFiles(Active, "*.tmp");

        // Assert.
        if (!backup)
        {
            readProblem.ShouldNotBeNull().ShouldContain("Ambiguous");
        }

        exception.ShouldBeOfType<IOException>();
        firstAfter.ShouldBe(Bytes('A'));
        secondAfter.ShouldBe(Bytes('B'));
        if (backup)
        {
            slotAfter.ShouldBe(Bytes('C'));
        }

        tempFiles.ShouldBeEmpty();
    }

    [Fact]
    public void Constructor_InstallDirectoryAlias_ProtectsItsActualTargetAndRefusesActiveLinks()
    {
        // Arrange.
        Directory.CreateDirectory(Install);
        string alias = Path.Combine(Root, "Alias");
        MakeLink(alias, Install, directory: true);

        // Act.
        var activeInsideInstall = Record.Exception(() => new PlayerSlotStorage(Path.Combine(Install, "Saves"), alias));
        var activeThroughAlias = Record.Exception(() => new PlayerSlotStorage(Path.Combine(alias, "Saves"), Install));
        string[] installEntries = Directory.GetFileSystemEntries(Install);

        // Assert.
        activeInsideInstall.ShouldBeOfType<IOException>();
        activeThroughAlias.ShouldBeOfType<IOException>();
        installEntries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteSlot_SlotOrBackupReparsePoint_RefusesToFollowIt(bool backup)
    {
        // Arrange.
        var storage = Open();
        Directory.CreateDirectory(Active);
        string original = Path.Combine(Install, "PLAYER1.U1");
        string slot = Path.Combine(Active, "PLAYER1.U1");
        File.WriteAllBytes(original, Bytes('I'));
        MakeLink(backup ? slot + ".bak" : slot, original, directory: false);
        if (backup)
        {
            File.WriteAllBytes(slot, Bytes('A'));
        }

        // Act.
        string? readProblem = null;
        if (!backup)
        {
            readProblem = storage.ReadSlot(1).Problem;
        }

        var exception = Record.Exception(() => Replace(storage, 'B'));
        byte[] originalAfter = File.ReadAllBytes(original);
        byte[]? slotAfter = null;
        if (backup)
        {
            slotAfter = File.ReadAllBytes(slot);
        }

        string[] tempFiles = Directory.GetFiles(Active, "*.tmp");

        // Assert.
        if (!backup)
        {
            readProblem.ShouldNotBeNull();
        }

        exception.ShouldBeOfType<IOException>();
        originalAfter.ShouldBe(Bytes('I'));
        if (backup)
        {
            slotAfter.ShouldBe(Bytes('A'));
        }

        tempFiles.ShouldBeEmpty();
    }

    public void Dispose() => _root.Delete(recursive: true);

    private static void Replace(PlayerSlotStorage storage, char name) =>
        storage.WriteSlot(1, new PlayerRecord(Bytes(name)), SlotWriteDisposition.ReplaceConfirmed,
            storage.CaptureReplacement(1));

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
        {
            return ResolveTestPath(target);
        }

        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    private static void MakeLink(string path, string target, bool directory)
    {
        try
        {
            if (directory)
            {
                Directory.CreateSymbolicLink(path, target);
            }
            else
            {
                File.CreateSymbolicLink(path, target);
            }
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
