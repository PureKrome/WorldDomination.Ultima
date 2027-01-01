using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;

public sealed class WriteSlotTests : PlayerSlotStorageTestsBase
{
    [Fact]
    public void WriteSlot_GivenANewSlot_ShouldOnlyCreateTheRequestedSlotAndPreserveAllBytes()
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
    public void WriteSlot_GivenCreateNewAfterARosterObservation_ShouldNotOverwriteTheNewOccupant(string arrivedName)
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
    public void WriteSlot_GivenAConfirmedReplacementOfAMissingSlot_ShouldNotCreateTheDirectoryOrSlot()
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
    public void WriteSlot_GivenAConfirmedReplacement_ShouldKeepExactlyOnePreviousVersionAndRespectCase()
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
    public void WriteSlot_GivenAnUnsafeBackupTarget_ShouldPreserveTheSlotAndCleanUpTemporaryFiles()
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
    public void WriteSlot_GivenWindowsDeniesTheFinalRename_ShouldReportFailureAndPreserveTheOldSlot()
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
    public void WriteSlot_GivenTheActivePathTurnsIntoAFile_ShouldReportFailureWithoutFallback()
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
    public void WriteSlot_GivenAmbiguousCaseMatches_ShouldFailWithoutChoosingEitherSpelling(bool backup)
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
    public void WriteSlot_GivenAReplacedCharacter_ShouldStartFreshAndKeepTheOldSidecarWithThePreviousRecord()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string written = Json(Name, PlayerRecordFixture.Seed, history: Entry(4));
        File.WriteAllText(path, written);
        byte[] replacement = (byte[])original.Clone(); // Same name and seed: identity alone must not revive the history.

        // Act.
        storage.WriteSlot(1, new PlayerRecord(replacement), SlotWriteDisposition.ReplaceConfirmed,
            storage.CaptureReplacement(1));
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(replacement));

        // Assert. A fresh, empty sidecar is written for the new character (#160).
        AssertEmptySidecar(path, Name, PlayerRecordFixture.Seed);
        File.ReadAllText(path + ".bak").ShouldBe(written);
        File.ReadAllBytes(RecordPath(storage, 1) + ".bak").ShouldBe(original);
        sidecar.QuestHistory.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteSlot_GivenASlotOrBackupReparsePoint_ShouldRefuseToFollowIt(bool backup)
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

    [Fact]
    public void WriteSlot_GivenANewCharacterInAnEmptySlotWithAStraySidecar_ShouldOverwriteItWithAnEmptyOne()
    {
        // Arrange.
        var storage = CreateStorage();
        string path = SidecarPath(storage, 2);
        string stray = Json("Gone", 1, history: Entry(2));
        File.WriteAllText(path, stray);

        // Act.
        storage.WriteSlot(2, new PlayerRecord(PlayerRecordFixture.Create()), SlotWriteDisposition.CreateNew);

        // Assert.
        AssertEmptySidecar(path, Name, PlayerRecordFixture.Seed);
        File.ReadAllText(path + ".bak").ShouldBe(stray);
        storage.ReadSidecar(2, new PlayerRecord(PlayerRecordFixture.Create())).QuestHistory.ShouldBeEmpty();
    }

    [Fact]
    public void WriteSlot_GivenANewCharacterInAnEmptySlot_ShouldCreateAnEmptySidecar()
    {
        // Arrange.
        var storage = CreateStorage();
        string path = SidecarPath(storage, 2);

        // Act.
        storage.WriteSlot(2, new PlayerRecord(PlayerRecordFixture.Create()), SlotWriteDisposition.CreateNew);

        // Assert.
        AssertEmptySidecar(path, Name, PlayerRecordFixture.Seed);
        File.Exists(path + ".bak").ShouldBeFalse();
    }
}
