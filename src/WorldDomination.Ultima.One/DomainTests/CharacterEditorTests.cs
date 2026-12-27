using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The shared apply function (U1-18, #165): bounds enforced, 820-byte round trips, every other byte kept.</summary>
public sealed class CharacterEditorTests
{
    // A record whose every byte differs from its neighbours, so a stray write shows. The readied items are 0.
    private static byte[] Opaque()
    {
        var bytes = new byte[PlayerRecord.Size];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)(i * 7 + 3);
        }

        foreach (int offset in new[] { 0x2a, 0x2c, 0x2e })
        {
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), 0);
        }

        return bytes;
    }

    private static void SetWord(byte[] bytes, int offset, int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    [Fact]
    public void Apply_EveryFieldAtItsMinimumAndMaximum_WritesOnlyThatWord()
    {
        // Arrange.
        var failures = new List<string>();
        foreach (var field in CharacterFields.All.Where(field => !field.IsReadied))
        {
            foreach (int value in new[] { field.Minimum, field.Maximum })
            {
                byte[] record = Opaque();
                byte[] original = record.ToArray();

                // Act.
                var result = CharacterEditor.Apply(record, CharacterEdit.Empty.With(field.Id, value));

                // Assert.
                int written = BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(field.Offset));
                var changed = Enumerable.Range(0, record.Length).Where(i => record[i] != original[i]).ToList();
                if (result is not CharacterEditResult.Applied || written != value || changed.Any(i => i < field.Offset || i > field.Offset + 1))
                {
                    failures.Add($"{field.Id}={value}");
                }
            }
        }

        failures.ShouldBeEmpty();
    }

    [Fact]
    public void Apply_ReadiedFieldsAtTheirLimits_AreWrittenWhenTheItemIsOwned()
    {
        // Arrange.
        byte[] record = Opaque();
        SetWord(record, 0x7e, 1); // Blaster (weapon 15).
        SetWord(record, 0x5e, 1); // Reflect suit (armour 5).
        SetWord(record, 0x94, 1); // Kill (spell 10).
        var edit = CharacterEdit.Empty.With("readied.weapon", 15).With("readied.armour", 5).With("readied.spell", 10);

        // Act.
        var result = CharacterEditor.Apply(record, edit);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x2a)).ShouldBe((short)15);
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x2e)).ShouldBe((short)5);
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x2c)).ShouldBe((short)10);
    }

    [Fact]
    public void Apply_EveryFieldTogether_KeepsEveryOtherByteIncludingNameSeedAndObjectTable()
    {
        // Arrange.
        byte[] record = Opaque();
        byte[] original = record.ToArray();
        var edit = CharacterEdit.Empty;
        foreach (var field in CharacterFields.All.Where(field => !field.IsReadied))
        {
            edit = edit.With(field.Id, field.Maximum);
        }

        // Act.
        var result = CharacterEditor.Apply(record, edit);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        var offsets = CharacterFields.All.Where(field => !field.IsReadied).SelectMany(field => new[] { field.Offset, field.Offset + 1 }).ToHashSet();
        for (int i = 0; i < record.Length; i++)
        {
            if (!offsets.Contains(i))
            {
                record[i].ShouldBe(original[i], $"byte {i:x}");
            }
        }

        record.AsSpan(0, 0x10).ToArray().ShouldBe(original.AsSpan(0, 0x10).ToArray());
        record.AsSpan(0x32, 2).ToArray().ShouldBe(original.AsSpan(0x32, 2).ToArray());
        record.AsSpan(0xb4).ToArray().ShouldBe(original.AsSpan(0xb4).ToArray());
        record.Length.ShouldBe(PlayerRecord.Size);
    }

    [Fact]
    public void Apply_ValueOneOutsideTheRange_IsRejectedAndNothingChanges()
    {
        // Arrange.
        var failures = new List<string>();
        foreach (var field in CharacterFields.All)
        {
            foreach (int value in new[] { field.Minimum - 1, field.Maximum + 1 })
            {
                byte[] record = Opaque();
                byte[] original = record.ToArray();

                // Act.
                var result = CharacterEditor.Apply(record, CharacterEdit.Empty.With(field.Id, value));

                // Assert.
                if (result is not CharacterEditResult.Rejected rejected || !record.AsSpan().SequenceEqual(original) || !rejected.Errors[0].Contains(field.Label, StringComparison.Ordinal))
                {
                    failures.Add($"{field.Id}={value}");
                }
            }
        }

        failures.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("name")]
    [InlineData("seed")]
    [InlineData("experience")]
    [InlineData("weapon.0")]
    [InlineData("armour.6")]
    public void Apply_AFieldThatIsNotOffered_IsRejectedAndNothingChanges(string id)
    {
        // Arrange.
        byte[] record = Opaque();
        byte[] original = record.ToArray();

        // Act.
        var result = CharacterEditor.Apply(record, CharacterEdit.Empty.With(id, 5));

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Rejected>().Errors[0].ShouldContain(id);
        record.ShouldBe(original);
    }

    [Fact]
    public void Apply_HitPointsAndGems_WriteTheirWordsAndKeepEveryOtherByte()
    {
        // Arrange.
        byte[] record = Opaque();
        byte[] original = record.ToArray();
        var edit = CharacterEdit.Empty.With("hitPoints", 1234).With("gem.0", 1).With("gem.1", 0).With("gem.2", 99).With("gem.3", 3);

        // Act.
        var result = CharacterEditor.Apply(record, edit);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x16)).ShouldBe((short)1234);
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x4c)).ShouldBe((short)1);
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x4e)).ShouldBe((short)0);
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x50)).ShouldBe((short)99);
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x52)).ShouldBe((short)3);
        for (int i = 0; i < record.Length; i++)
        {
            if (i is (>= 0x16 and < 0x18) or (>= 0x4c and < 0x54))
            {
                continue;
            }

            record[i].ShouldBe(original[i], $"byte 0x{i:x2}");
        }
    }

    [Theory]
    [InlineData("hitPoints", 0)]
    [InlineData("hitPoints", 10_000)]
    [InlineData("gem.0", -1)]
    [InlineData("gem.3", 100)]
    public void Apply_HitPointsOrGemsOutOfRange_AreRejectedAndNothingChanges(string id, int value)
    {
        // Arrange.
        byte[] record = Opaque();
        byte[] original = record.ToArray();

        // Act.
        var result = CharacterEditor.Apply(record, CharacterEdit.Empty.With(id, value));

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Rejected>();
        record.ShouldBe(original);
    }

    [Fact]
    public void Apply_OneBadValueAmongGoodOnes_RejectsTheWholeEdit()
    {
        // Arrange.
        byte[] record = Opaque();
        byte[] original = record.ToArray();
        var edit = CharacterEdit.Empty.With("strength", 50).With("coins", 10_000);

        // Act.
        var result = CharacterEditor.Apply(record, edit);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Rejected>().Errors.Count.ShouldBe(1);
        record.ShouldBe(original);
    }

    [Fact]
    public void Apply_ReadiedItemTheCharacterDoesNotOwn_IsRejectedUnlessItIsOwnedInTheSameEdit()
    {
        // Arrange.
        byte[] record = Opaque();
        SetWord(record, 0x66, 0); // Axe (weapon 3) not owned.

        // Act.
        var notOwned = CharacterEditor.Apply(record, CharacterEdit.Empty.With("readied.weapon", 3));
        var ownedTogether = CharacterEditor.Apply(record, CharacterEdit.Empty.With("readied.weapon", 3).With("weapon.3", 2));

        // Assert.
        notOwned.ShouldBeOfType<CharacterEditResult.Rejected>().Errors[0].ShouldContain("not owned");
        ownedTogether.ShouldBeOfType<CharacterEditResult.Applied>();
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x2a)).ShouldBe((short)3);
    }

    [Fact]
    public void Apply_TakingTheLastOfTheReadiedItem_IsRejectedButHandsAreAlwaysOwned()
    {
        // Arrange.
        byte[] record = Opaque();
        SetWord(record, 0x66, 1);
        SetWord(record, 0x2a, 3);

        // Act.
        var dropsLast = CharacterEditor.Apply(record, CharacterEdit.Empty.With("weapon.3", 0));
        var handsFirst = CharacterEditor.Apply(record, CharacterEdit.Empty.With("readied.weapon", 0).With("weapon.3", 0));

        // Assert.
        dropsLast.ShouldBeOfType<CharacterEditResult.Rejected>();
        handsFirst.ShouldBeOfType<CharacterEditResult.Applied>();
        BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(0x66)).ShouldBe((short)0);
    }

    [Fact]
    public void Apply_ARecordThatAlreadyReadiesAnUnownedItem_IsNotRefusedForAnUnrelatedChange()
    {
        // Arrange.
        byte[] record = Opaque();
        SetWord(record, 0x2e, 4);
        SetWord(record, 0x5c, 0); // Vacuum suit not owned but readied, as an older save may be.

        // Act.
        var result = CharacterEditor.Apply(record, CharacterEdit.Empty.With("strength", 60));

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
    }

    [Fact]
    public void Apply_OnAPlayerRecord_ReturnsAnEditedCopyAndLeavesTheSourceAlone()
    {
        // Arrange.
        var source = new PlayerRecord(Opaque());
        byte[] before = source.Bytes.ToArray();

        // Act.
        var applied = CharacterEditor.Apply(source, CharacterEdit.Empty.With("food", 777), out var edited);
        var rejected = CharacterEditor.Apply(source, CharacterEdit.Empty.With("food", 0), out var none);

        // Assert.
        applied.ShouldBeOfType<CharacterEditResult.Applied>();
        edited.ShouldNotBeNull();
        edited.Bytes.Length.ShouldBe(PlayerRecord.Size);
        BinaryPrimitives.ReadInt16LittleEndian(edited.Bytes[0x28..]).ShouldBe((short)777);
        source.Bytes.ToArray().ShouldBe(before);
        rejected.ShouldBeOfType<CharacterEditResult.Rejected>();
        none.ShouldBeNull();
    }

    [Fact]
    public void Read_ReturnsTheSignedWordTheGameReads()
    {
        // Arrange.
        byte[] record = Opaque();
        SetWord(record, 0x24, -2);

        // Act.
        int coins = CharacterEditor.Read(record, CharacterFields.Find("coins")!);

        // Assert.
        coins.ShouldBe(-2);
    }

    [Fact]
    public void Validate_ARecordOfTheWrongSize_IsAProgrammerError()
    {
        // Arrange.
        var edit = CharacterEdit.Empty;

        // Act.
        var failure = Record.Exception(() => CharacterEditor.Validate(new byte[819], edit));
        var readFailure = Record.Exception(() => CharacterEditor.Read(new byte[10], CharacterFields.All[0]));

        // Assert.
        failure.ShouldBeOfType<ArgumentException>();
        readFailure.ShouldBeOfType<ArgumentException>();
    }

    [Fact]
    public void Edit_With_ReturnsANewEditAndReplacesAnEarlierValue()
    {
        // Arrange.
        var first = CharacterEdit.Empty.With("coins", 5);

        // Act.
        var second = first.With("COINS", 9);

        // Assert.
        first.Values["coins"].ShouldBe(5);
        second.Values["coins"].ShouldBe(9);
        second.Values.Count.ShouldBe(1);
        CharacterEdit.Empty.IsEmpty.ShouldBeTrue();
        Should.Throw<ArgumentException>(() => first.With(" ", 1));
    }
}
