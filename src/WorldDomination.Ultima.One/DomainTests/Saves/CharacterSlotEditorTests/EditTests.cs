namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterSlotEditorTests;

/// <summary>Editing a character in its slot file (the launcher's action, U1-18, #165): the U1-07 staged write and the U1-15 sidecar.</summary>
public sealed class EditTests : CharacterSlotEditorTestsBase
{
    [Fact]
    public void Edit_GivenEditedWords_ShouldChangeOnlyThoseWordsAndKeepTheSidecarWithItsIdentity()
    {
        // Arrange.
        var storage = Storage(_scratch, "one");
        byte[] original = Character();
        File.WriteAllBytes(RecordPath(storage, 1), original);
        File.WriteAllText(RecordPath(storage, 1) + ".json", SidecarJson);
        var edit = CharacterEdit.Empty.With("strength", 77).With("coins", 9999).With("weapon.3", 4).With("race", 3);

        // Act.
        var result = CharacterSlotEditor.Edit(storage, 1, edit);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        byte[] written = File.ReadAllBytes(RecordPath(storage, 1));
        written.Length.ShouldBe(PlayerRecord.Size);
        byte[] expected = original.ToArray();
        BinaryPrimitives.WriteInt16LittleEndian(expected.AsSpan(0x18), 77);
        BinaryPrimitives.WriteInt16LittleEndian(expected.AsSpan(0x24), 9999);
        BinaryPrimitives.WriteInt16LittleEndian(expected.AsSpan(0x66), 4);
        BinaryPrimitives.WriteInt16LittleEndian(expected.AsSpan(0x10), 3);
        written.ShouldBe(expected);
        File.ReadAllBytes(RecordPath(storage, 1) + ".bak").ShouldBe(original);
        var identity = SlotIdentity.From(new PlayerRecord(written));
        identity.ShouldBe(SlotIdentity.From(new PlayerRecord(original)));
        var sidecar = JsonNode.Parse(File.ReadAllText(RecordPath(storage, 1) + ".json"))!;
        ((string?)sidecar["identity"]!["name"]).ShouldBe(identity.Name);
        ((int?)sidecar["identity"]!["seed"]).ShouldBe(identity.Seed);
        sidecar["questHistory"]!.AsArray().Count.ShouldBe(1);
        ((bool?)sidecar["futureFeature"]!["kept"]).ShouldBe(true);
        storage.ReadSidecar(1, new PlayerRecord(written)).QuestHistory.Count.ShouldBe(1);
    }

    [Fact]
    public void Edit_GivenASlotWithoutASidecar_ShouldWriteOneForTheSameCharacter()
    {
        // Arrange.
        var storage = Storage(_scratch, "two");
        File.WriteAllBytes(RecordPath(storage, 2), Character());

        // Act.
        var result = CharacterSlotEditor.Edit(storage, 2, CharacterEdit.Empty.With("food", 500));

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        var sidecar = JsonNode.Parse(File.ReadAllText(RecordPath(storage, 2) + ".json"))!;
        ((string?)sidecar["identity"]!["name"]).ShouldBe("QA Walker");
        ((int?)sidecar["identity"]!["seed"]).ShouldBe(PlayerRecordFixture.Seed);
    }

    [Fact]
    public void Edit_GivenARejectedValue_ShouldLeaveTheSlotAndItsBackupAlone()
    {
        // Arrange.
        var storage = Storage(_scratch, "three");
        byte[] original = Character();
        File.WriteAllBytes(RecordPath(storage, 1), original);

        // Act.
        var result = CharacterSlotEditor.Edit(storage, 1, CharacterEdit.Empty.With("coins", 10_000));

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Rejected>();
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(original);
        File.Exists(RecordPath(storage, 1) + ".bak").ShouldBeFalse();
    }

    [Fact]
    public void Edit_GivenAnEmptyOrUnusableSlot_ShouldFailWithTheReason()
    {
        // Arrange.
        var storage = Storage(_scratch, "four");
        File.WriteAllBytes(RecordPath(storage, 2), new byte[5]);

        // Act.
        var empty = CharacterSlotEditor.Edit(storage, 1, CharacterEdit.Empty.With("food", 5));
        var unusable = CharacterSlotEditor.Edit(storage, 2, CharacterEdit.Empty.With("food", 5));

        // Assert.
        empty.ShouldBeOfType<CharacterEditResult.Failed>().Reason.ShouldContain("no character");
        unusable.ShouldBeOfType<CharacterEditResult.Failed>().Reason.ShouldBe("Invalid save size");
        File.Exists(RecordPath(storage, 1)).ShouldBeFalse();
    }

    [Fact]
    public void Edit_GivenASlotThatNowHoldsAnotherCharacter_ShouldRefuseTheEdit()
    {
        // Arrange.
        var storage = Storage(_scratch, "five");
        byte[] original = Character();
        File.WriteAllBytes(RecordPath(storage, 1), original);
        var shown = SlotIdentity.From(new PlayerRecord(original));
        byte[] other = original.ToArray();
        BinaryPrimitives.WriteUInt16LittleEndian(other.AsSpan(0x32), 1);
        File.WriteAllBytes(RecordPath(storage, 1), other);

        // Act.
        var result = CharacterSlotEditor.Edit(storage, 1, CharacterEdit.Empty.With("food", 5), shown);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Failed>().Reason.ShouldContain("different character");
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(other);
    }

    [Fact]
    public void Edit_GivenASlotThatCannotBeReplaced_ShouldReportFailedWithoutThrowing()
    {
        // Arrange.
        var storage = Storage(_scratch, "six");
        File.WriteAllBytes(RecordPath(storage, 1), Character());
        using var locked = new FileStream(RecordPath(storage, 1), FileMode.Open, FileAccess.Read, FileShare.None);

        // Act.
        var result = CharacterSlotEditor.Edit(storage, 1, CharacterEdit.Empty.With("food", 5));

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Failed>();
    }

    [Fact]
    public void Edit_GivenNullArguments_ShouldThrowArgumentNullException()
    {
        // Arrange.
        var storage = Storage(_scratch, "seven");

        // Act.
        var noStorage = Record.Exception(() => CharacterSlotEditor.Edit(null!, 1, CharacterEdit.Empty));
        var noEdit = Record.Exception(() => CharacterSlotEditor.Edit(storage, 1, null!));

        // Assert.
        noStorage.ShouldBeOfType<ArgumentNullException>();
        noEdit.ShouldBeOfType<ArgumentNullException>();
    }
}
