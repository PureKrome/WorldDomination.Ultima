namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// The in-game overlay (a running OUT session saved on Q) and the launcher (the slot rewritten directly) share one apply function, so the same
/// edit gives the same record, the same sidecar and the same identity (U1-18, #165).
/// </summary>
public sealed class EditCharacterTests : OutSessionTestsBase
{
    [Fact]
    public void EditCharacter_GivenARunningRecord_ShouldChangeItInMemoryOnlyUntilQ()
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
    public void EditCharacter_GivenARejectedOrEmptyEdit_ShouldChangeNothingAndMarkNothingUnsaved()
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
    public void EditCharacter_GivenAPromptIsOpen_ShouldRefuseUntilItEnds()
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
