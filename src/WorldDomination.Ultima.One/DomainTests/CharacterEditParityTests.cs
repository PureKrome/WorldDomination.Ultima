using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// The in-game overlay (a running OUT session saved on Q) and the launcher (the slot rewritten directly) share one apply function, so the same
/// edit gives the same record, the same sidecar and the same identity (U1-18, #165).
/// </summary>
public sealed class CharacterEditParityTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-char-parity-");

    public void Dispose() => _scratch.Delete(recursive: true);

    private static OutSession Start(PlayerSlotStorage storage) =>
        OutSession.Start(new OutHandoff(VideoAdapter.Ega, 1), storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);

    private static string RecordPath(PlayerSlotStorage storage) => Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(1));

    private PlayerSlotStorage Seeded(string name)
    {
        var storage = CharacterSlotEditorTests.Storage(_scratch, name);
        File.WriteAllBytes(RecordPath(storage), CharacterSlotEditorTests.Character());
        return storage;
    }

    private static CharacterEdit BigEdit() => CharacterEdit.Empty
        .With("race", 2).With("class", 3).With("sex", 1)
        .With("strength", 99).With("agility", 10).With("stamina", 55).With("charisma", 12).With("wisdom", 5).With("intelligence", 70)
        .With("coins", 1234).With("food", 9999)
        .With("armour.2", 255).With("weapon.5", 3).With("spell.4", 9)
        .With("readied.weapon", 5).With("readied.armour", 2).With("readied.spell", 4);

    [Fact]
    public void SaveAfterAnOverlayEdit_AndTheLauncherAction_WriteByteIdenticalRecordsAndSidecars()
    {
        // Arrange.
        var overlayStorage = Seeded("overlay");
        var launcherStorage = Seeded("launcher");
        var session = Start(overlayStorage);
        var edit = BigEdit();

        // Act.
        var inGame = session.EditCharacter(edit);
        bool pendingBeforeSave = session.HasUnsavedCharacterEdits;
        string? problem = session.Save();
        var viaLauncher = CharacterSlotEditor.Edit(launcherStorage, 1, edit);

        // Assert.
        inGame.ShouldBeOfType<CharacterEditResult.Applied>();
        viaLauncher.ShouldBeOfType<CharacterEditResult.Applied>();
        pendingBeforeSave.ShouldBeTrue();
        problem.ShouldBeNull();
        session.HasUnsavedCharacterEdits.ShouldBeFalse();
        byte[] fromOverlay = File.ReadAllBytes(RecordPath(overlayStorage));
        byte[] fromLauncher = File.ReadAllBytes(RecordPath(launcherStorage));
        fromOverlay.Length.ShouldBe(PlayerRecord.Size);
        fromOverlay.ShouldBe(fromLauncher);
        File.ReadAllText(RecordPath(overlayStorage) + ".json").ShouldBe(File.ReadAllText(RecordPath(launcherStorage) + ".json"));
        SlotIdentity.From(new PlayerRecord(fromOverlay)).ShouldBe(SlotIdentity.From(new PlayerRecord(CharacterSlotEditorTests.Character())));
        overlayStorage.ReadSidecar(1, new PlayerRecord(fromOverlay)).Identity.ShouldBe(new SlotIdentity("QA Walker", PlayerRecordFixture.Seed));
    }

    [Fact]
    public void Save_WithoutAnyEdit_ReproducesTheLoadedRecordByteForByte()
    {
        // Arrange.
        var storage = Seeded("control");
        byte[] original = File.ReadAllBytes(RecordPath(storage));
        var session = Start(storage);

        // Act.
        string? problem = session.Save();

        // Assert. The control for the parity test: only the edit differs from a plain Q.
        problem.ShouldBeNull();
        File.ReadAllBytes(RecordPath(storage)).ShouldBe(original);
    }

    [Fact]
    public void EditCharacter_ChangesTheRunningRecordInMemoryOnlyUntilQ()
    {
        // Arrange.
        var storage = Seeded("memory");
        byte[] original = File.ReadAllBytes(RecordPath(storage));
        var session = Start(storage);

        // Act.
        var result = session.EditCharacter(CharacterEdit.Empty.With("coins", 4321).With("race", 1));
        int coins = session.Coins;
        int race = session.CharacterValue(CharacterFields.Find("race")!);
        byte[] onDisk = File.ReadAllBytes(RecordPath(storage));
        var transfer = session.CaptureTransfer();

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        coins.ShouldBe(4321);
        race.ShouldBe(1);
        onDisk.ShouldBe(original);
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[0x24..]).ShouldBe((short)4321);
        session.CharacterName.ShouldBe("QA Walker");
    }

    [Fact]
    public void EditCharacter_ARejectedOrEmptyEdit_ChangesNothingAndMarksNothingUnsaved()
    {
        // Arrange.
        var storage = Seeded("rejected");
        var session = Start(storage);
        byte[] before = session.CaptureTransfer().Record.Bytes.ToArray();

        // Act.
        var rejected = session.EditCharacter(CharacterEdit.Empty.With("coins", 10_000));
        var empty = session.EditCharacter(CharacterEdit.Empty);

        // Assert.
        rejected.ShouldBeOfType<CharacterEditResult.Rejected>();
        empty.ShouldBeOfType<CharacterEditResult.Applied>();
        session.HasUnsavedCharacterEdits.ShouldBeFalse();
        session.CaptureTransfer().Record.Bytes.ToArray().ShouldBe(before);
        Should.Throw<ArgumentNullException>(() => session.EditCharacter(null!));
    }

    [Fact]
    public void EditCharacter_WhileAPromptIsOpen_IsRefusedUntilItEnds()
    {
        // Arrange.
        var storage = Seeded("busy");
        var session = Start(storage);
        _ = session.Interact('Z');

        // Act.
        bool canEditDuringPrompt = session.CanEditCharacter;
        var refused = session.EditCharacter(CharacterEdit.Empty.With("coins", 5));

        // Assert.
        canEditDuringPrompt.ShouldBeFalse();
        refused.ShouldBeOfType<CharacterEditResult.Failed>();
        session.HasUnsavedCharacterEdits.ShouldBeFalse();
    }
}
