using WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

namespace WorldDomination.Ultima.One.DomainTests.Gen.GenSessionTests;

/// <summary>Tests the GEN Continue handoff using a synthetic player record.</summary>
public sealed class PressKeyTests : OutSessionTestsBase
{
    [Fact]
    public void PressKey_GivenAMalformedFirstSlotAndGenerate_ShouldCreateTheNextAndContinueReadOnly()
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
    public void PressKey_GivenAFullRoster_ShouldRequireExplicitReplacementAndBackUpAMalformedSlot()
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
    public void PressKey_GivenAnotherStorageReplacedTheApprovedOccupant_ShouldRejectWithoutTouchingActiveOrBackup()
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
    public void PressKey_GivenAMalformedOccupantChangesBeyondTheRosterRead_ShouldRejectTheEarlierApproval()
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
    public void PressKey_GivenAnEmptyContinueThenTheSlotBecomesOccupied_ShouldReportFailureAndPreserveTheArrival()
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

    [Theory]
    [InlineData(VideoAdapter.Ega, null, '1')]
    [InlineData(VideoAdapter.Cga, "C", '2')]
    [InlineData(VideoAdapter.Tandy, null, '4')]
    public void PressKey_GivenAnOccupiedSlot_ShouldPreserveTheAdapterAndTheOneBasedSlot(
        VideoAdapter adapter, string? argument, char number)
    {
        // Arrange.
        int slot = number - '0';
        var session = new GenSession(new(adapter, argument), n => n == slot ? new("Avatar") : default);

        // Act.
        bool openedSelection = session.PressKey('B');
        string? slotName = session.Slots[slot - 1].Name;
        bool selected = session.PressKey(number);

        // Assert.
        openedSelection.ShouldBeTrue();
        slotName.ShouldBe("Avatar");
        selected.ShouldBeTrue();
        session.Screen.ShouldBe(GenScreen.OutPlaceholder);
        session.Handoff.ShouldBe(new OutHandoff(adapter, slot));
    }

    [Fact]
    public void PressKey_GivenSelectionWithGaps_ShouldIgnoreMissingAndInvalidSlotsUntilEscape()
    {
        // Arrange.
        var session = new GenSession(new(VideoAdapter.Ega, null), n => n switch
        {
            2 => new(null, "Invalid save size"),
            4 => new("Avatar"),
            _ => default
        });
        session.PressKey('b');

        // Act.
        var ignored = new List<bool>();
        foreach (char key in "01235\r")
        {
            ignored.Add(session.PressKey(key));
        }

        var handoff = session.Handoff;
        bool escaped = session.PressKey('\u001b');

        // Assert.
        ignored.ShouldAllBe(r => r == false);
        handoff.ShouldBeNull();
        escaped.ShouldBeTrue();
        session.Screen.ShouldBe(GenScreen.MainMenu);
    }

    [Fact]
    public void PressKey_GivenAnEmptyRoster_ShouldOfferCreationWithoutWritingOrHandingOff()
    {
        // Arrange.
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        session.PressKey('b');

        // Act.
        bool hasCharacters = session.HasCharacters;
        bool startedCreation = session.PressKey('\r');
        var creationScreen = session.Screen;
        int creationSlot = session.Creation.Slot;
        var handoff = session.Handoff;
        session.PressKey('\u001b');
        var screenAfterEscape = session.Screen;
        bool openedAgain = session.PressKey('a');
        session.PressKey('\u001b');
        var screenAfterSecondEscape = session.Screen;

        // Assert.
        hasCharacters.ShouldBeFalse();
        startedCreation.ShouldBeTrue();
        creationScreen.ShouldBe(GenScreen.Creation);
        creationSlot.ShouldBe(1);
        handoff.ShouldBeNull();
        screenAfterEscape.ShouldBe(GenScreen.MainMenu);
        openedAgain.ShouldBeTrue();
        screenAfterSecondEscape.ShouldBe(GenScreen.MainMenu);
    }

    [Fact]
    public void PressKey_GivenAFailedOutLoadThatCanReturnToTheMenu_ShouldClearTheHandoff()
    {
        // Arrange.
        var gen = new GenSession(new(VideoAdapter.Ega, null), _ => new("Scout"));
        gen.PressKey('B');
        gen.PressKey('1');

        // Act.
        gen.PressKey('\u001b');
        var screen = gen.Screen;
        var handoff = gen.Handoff;

        // Assert.
        screen.ShouldBe(GenScreen.MainMenu);
        handoff.ShouldBeNull();
    }

    /// <summary>Verifies that selecting slot 4 hands off the Tandy adapter and slot without Enter.</summary>
    [Fact]
    public void PressKey_GivenASyntheticPlayerRecord_ShouldContinueAndHandOffTheSelectedSlot()
    {
        const int occupiedSlot = 4;
        var record = PlayerRecordFixture.Create();
        var session = new GenSession(
            new(VideoAdapter.Tandy, null),
            number => number == occupiedSlot ? SaveSlot.Read(record) : default);

        // GEN 1000:16dc selects the occupied slot without Enter (docs/ultima1/exe/GEN.EXE.md).
        session.PressKey('B');
        session.PressKey('4');

        // GEN 1000:1643 carries the adapter and one-based slot into OUT.
        Assert.Equal(new OutHandoff(VideoAdapter.Tandy, occupiedSlot), session.Handoff);
    }
}
