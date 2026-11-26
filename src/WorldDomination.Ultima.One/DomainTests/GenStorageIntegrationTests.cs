using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GenStorageIntegrationTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-gen-flow-");

    [Fact]
    public void PressKey_GenerateWithMalformedFirstSlot_CreatesNextAndContinuesReadOnly()
    {
        // Arrange.
        var (gen, storage) = Start();
        Directory.CreateDirectory(storage.ActiveDirectory);
        string malformed = Path.Combine(storage.ActiveDirectory, "PLAYER1.U1");
        File.WriteAllBytes(malformed, [1]);
        string save = Path.Combine(storage.ActiveDirectory, "PLAYER2.U1");
        var reads = new List<string>();

        // Act.
        bool generateHandled = gen.PressKey('A');
        int creationSlot = gen.Creation.Slot;
        FinishCreation(gen, "Parity");
        var screenAfterCreation = gen.Screen;
        var handoffAfterCreation = gen.Handoff;
        byte[] malformedAfterCreation = File.ReadAllBytes(malformed);

        bool continueHandled = gen.PressKey('b');
        string? malformedProblem = gen.Slots[0].Problem;
        bool malformedSlotHandled = gen.PressKey('1');
        string? createdName = gen.Slots[1].Name;
        bool createdSlotHandled = gen.PressKey('2');
        OutHandoff? handoff = gen.Handoff;

        byte[] before = File.ReadAllBytes(save);
        var outSession = OutSession.Start(handoff!.Value, storage, (file, size) =>
        {
            reads.Add(file);
            return Enumerable.Repeat((byte)(file == "MAP.BIN" ? 0x11 : 0), size).ToArray();
        });
        var readsAfterStart = reads.ToArray();
        var position = outSession.Position;
        int hitPoints = outSession.HitPoints;
        var moveResult = outSession.Move(OutDirection.East);
        byte[] after = File.ReadAllBytes(save);
        int entryCount = Directory.GetFileSystemEntries(storage.ActiveDirectory).Length;

        // Assert.
        generateHandled.ShouldBeTrue();
        creationSlot.ShouldBe(2);
        screenAfterCreation.ShouldBe(GenScreen.MainMenu);
        handoffAfterCreation.ShouldBeNull();
        malformedAfterCreation.ShouldBe(new byte[] { 1 });
        continueHandled.ShouldBeTrue();
        malformedProblem.ShouldBe("Invalid save size");
        malformedSlotHandled.ShouldBeFalse();
        createdName.ShouldBe("Parity");
        createdSlotHandled.ShouldBeTrue();
        handoff.ShouldBe(new OutHandoff(VideoAdapter.Ega, 2));
        readsAfterStart.ShouldBe(new[] { "EGATILES.BIN", "MAP.BIN" });
        position.ShouldBe((49, 40));
        hitPoints.ShouldBe(150);
        moveResult.ShouldBe(OutMoveResult.Moved);
        after.ShouldBe(before);
        entryCount.ShouldBe(3); // Malformed slot 1, new slot 2 and its empty sidecar (#160).
    }

    [Fact]
    public void PressKey_FullRoster_RequiresExplicitReplacementAndBacksUpMalformedSlot()
    {
        // Arrange.
        var (gen, storage) = Start();
        Directory.CreateDirectory(storage.ActiveDirectory);
        foreach (int slot in Enumerable.Range(1, 4))
        {
            File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot)), [(byte)slot]);
        }

        // Act.
        bool continueHandled = gen.PressKey('b');
        bool enterOnMalformedHandled = gen.PressKey('\r');
        bool escapeHandled = gen.PressKey('\u001b');
        bool generateHandled = gen.PressKey('a');
        var screenAfterGenerate = gen.Screen;
        bool invalidSlotHandled = gen.PressKey('5');
        bool slot3Handled = gen.PressKey('3');
        var screenAfterSlot3 = gen.Screen;
        int replacementSlot = gen.ReplacementSlot;
        bool enterOnConfirmationHandled = gen.PressKey('\r');
        bool declineHandled = gen.PressKey('n');
        var screenAfterDecline = gen.Screen;
        int entriesAfterDecline = Directory.GetFileSystemEntries(storage.ActiveDirectory).Length;
        bool reselectHandled = gen.PressKey('3');
        bool confirmHandled = gen.PressKey('Y');
        var screenAfterConfirm = gen.Screen;
        int creationSlot = gen.Creation.Slot;
        FinishCreation(gen, "New");
        var finalScreen = gen.Screen;
        string? savedName = storage.ReadSlot(3).Name;
        byte[] backup = File.ReadAllBytes(Path.Combine(storage.ActiveDirectory, "PLAYER3.U1.bak"));

        // Assert.
        continueHandled.ShouldBeTrue();
        enterOnMalformedHandled.ShouldBeFalse();
        escapeHandled.ShouldBeTrue();
        generateHandled.ShouldBeTrue();
        screenAfterGenerate.ShouldBe(GenScreen.ReplacementSelection);
        invalidSlotHandled.ShouldBeFalse();
        slot3Handled.ShouldBeTrue();
        screenAfterSlot3.ShouldBe(GenScreen.ReplacementConfirmation);
        replacementSlot.ShouldBe(3);
        enterOnConfirmationHandled.ShouldBeFalse();
        declineHandled.ShouldBeTrue();
        screenAfterDecline.ShouldBe(GenScreen.ReplacementSelection);
        entriesAfterDecline.ShouldBe(4);
        reselectHandled.ShouldBeTrue();
        confirmHandled.ShouldBeTrue();
        screenAfterConfirm.ShouldBe(GenScreen.Creation);
        creationSlot.ShouldBe(3);
        finalScreen.ShouldBe(GenScreen.MainMenu);
        savedName.ShouldBe("New");
        backup.ShouldBe(new byte[] { 3 });
    }

    [Fact]
    public void PressKey_AnotherStorageReplacesApprovedOccupant_RejectsWithoutTouchingActiveOrBackup()
    {
        // Arrange.
        var (gen, first) = Start();
        var second = new PlayerSlotStorage(first.ActiveDirectory, Path.Combine(ResolveTestPath(_scratch), "Install"));
        Directory.CreateDirectory(first.ActiveDirectory);
        foreach (int slot in Enumerable.Range(1, 4))
        {
            File.WriteAllBytes(Path.Combine(first.ActiveDirectory, SaveSlot.FileName(slot)), [(byte)slot]);
        }

        string path = Path.Combine(first.ActiveDirectory, "PLAYER3.U1");
        byte[] arrived = new byte[820];
        "Other"u8.CopyTo(arrived);

        // Act.
        var handledKeys = new List<bool>();
        foreach (char key in "A3Y")
        {
            handledKeys.Add(gen.PressKey(key));
        }

        var stepAfterApproval = gen.Creation.Step;
        second.WriteSlot(3, new PlayerRecord(arrived), SlotWriteDisposition.ReplaceConfirmed, second.CaptureReplacement(3));
        FinishCreation(gen, "Stale");
        var screen = gen.Screen;
        string? saveProblem = gen.SaveProblem;
        byte[] active = File.ReadAllBytes(path);
        byte[] backup = File.ReadAllBytes(path + ".bak");
        int entryCount = Directory.GetFileSystemEntries(first.ActiveDirectory).Length;

        // Assert.
        handledKeys.ShouldAllBe(handled => handled);
        stepAfterApproval.ShouldBe(GenCreationStep.Allocation);
        screen.ShouldBe(GenScreen.SaveError);
        saveProblem.ShouldNotBeNull().ShouldContain("confirmed save slot changed");
        active.ShouldBe(arrived);
        backup.ShouldBe(new byte[] { 3 });
        entryCount.ShouldBe(6); // Four slots, slot 3's .bak, and the sidecar the other storage wrote (#160).
    }

    [Fact]
    public void PressKey_MalformedOccupantChangesBeyondRosterRead_RejectsEarlierApproval()
    {
        // Arrange.
        var (gen, storage) = Start();
        Directory.CreateDirectory(storage.ActiveDirectory);
        var oversized = new byte[1000];
        for (int slot = 1; slot <= 4; slot++)
        {
            File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot)), oversized);
        }

        string path = Path.Combine(storage.ActiveDirectory, "PLAYER3.U1");

        // Act.
        var handledKeys = new List<bool>();
        foreach (char key in "A3")
        {
            handledKeys.Add(gen.PressKey(key));
        }

        var screenAfterSelection = gen.Screen;
        oversized[^1] = 1;
        File.WriteAllBytes(path, oversized);
        bool confirmHandled = gen.PressKey('Y');
        FinishCreation(gen, "Stale");
        var screen = gen.Screen;
        byte[] active = File.ReadAllBytes(path);
        bool backupExists = File.Exists(path + ".bak");
        int entryCount = Directory.GetFileSystemEntries(storage.ActiveDirectory).Length;

        // Assert.
        handledKeys.ShouldAllBe(handled => handled);
        screenAfterSelection.ShouldBe(GenScreen.ReplacementConfirmation);
        confirmHandled.ShouldBeTrue();
        screen.ShouldBe(GenScreen.SaveError);
        active.ShouldBe(oversized);
        backupExists.ShouldBeFalse();
        entryCount.ShouldBe(4);
    }

    [Fact]
    public void PressKey_EmptyContinueThenSlotBecomesOccupied_ReportsFailureAndPreservesArrival()
    {
        // Arrange.
        var (gen, storage) = Start();
        string save = Path.Combine(storage.ActiveDirectory, "PLAYER1.U1");

        // Act.
        bool continueHandled = gen.PressKey('B');
        bool enterHandled = gen.PressKey('\r');
        var screenAfterEnter = gen.Screen;
        int creationSlot = gen.Creation.Slot;
        Directory.CreateDirectory(storage.ActiveDirectory);
        File.WriteAllBytes(save, [1]);
        FinishCreation(gen, "New");
        var screenAfterFinish = gen.Screen;
        string? saveProblem = gen.SaveProblem;
        var handoff = gen.Handoff;
        byte[] arrival = File.ReadAllBytes(save);
        string[] entries = Directory.GetFileSystemEntries(storage.ActiveDirectory);
        bool yesHandled = gen.PressKey('Y');
        bool dismissHandled = gen.PressKey('\r');
        var screenAfterDismiss = gen.Screen;
        string? problemAfterDismiss = gen.SaveProblem;

        // Assert.
        continueHandled.ShouldBeTrue();
        enterHandled.ShouldBeTrue();
        screenAfterEnter.ShouldBe(GenScreen.Creation);
        creationSlot.ShouldBe(1);
        screenAfterFinish.ShouldBe(GenScreen.SaveError);
        saveProblem.ShouldNotBeNull().ShouldContain("occupied");
        handoff.ShouldBeNull();
        arrival.ShouldBe(new byte[] { 1 });
        entries.ShouldHaveSingleItem().ShouldBe(save);
        yesHandled.ShouldBeFalse();
        dismissHandled.ShouldBeTrue();
        screenAfterDismiss.ShouldBe(GenScreen.MainMenu);
        problemAfterDismiss.ShouldBeNull();
    }

    [Fact]
    public void Start_OutSlotDisappearsAfterSelection_DoesNotReadAssetsOrFallBack()
    {
        // Arrange.
        var (gen, storage) = Start();
        bool generateHandled = gen.PressKey('a');
        FinishCreation(gen, "New");
        bool continueHandled = gen.PressKey('b');
        bool slotHandled = gen.PressKey('1');
        OutHandoff? handoff = gen.Handoff;
        File.Delete(Path.Combine(storage.ActiveDirectory, "PLAYER1.U1"));

        // Act.
        var exception = Record.Exception(() => OutSession.Start(handoff!.Value, storage,
            (name, _) => throw new InvalidOperationException($"Unexpected asset read: {name}")));

        // Assert.
        generateHandled.ShouldBeTrue();
        continueHandled.ShouldBeTrue();
        slotHandled.ShouldBeTrue();
        handoff.ShouldNotBeNull();
        exception.ShouldBeOfType<IOException>();
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    private (GenSession Session, PlayerSlotStorage Storage) Start()
    {
        string root = ResolveTestPath(_scratch);
        string install = Directory.CreateDirectory(Path.Combine(root, "Install")).FullName;
        var storage = new PlayerSlotStorage(Path.Combine(root, "Saves"), install);
        return (new GenSession(new(VideoAdapter.Ega, null), storage, new FixedClock()), storage);
    }

    private static string ResolveTestPath(DirectoryInfo info)
    {
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
        {
            return ResolveTestPath(target);
        }

        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    private static void FinishCreation(GenSession gen, string name)
    {
        foreach (char key in new string(GenCreation.Right, 15) + GenCreation.Down +
            new string(GenCreation.Right, 15) + " AAA" + name + "\rY")
        {
            gen.PressKey(key).ShouldBeTrue();
        }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
