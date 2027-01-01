using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Saves;
using static WorldDomination.Ultima.One.DomainTests.Saves.CharacterEditorTests.CharacterEditorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterEditorTests;

/// <summary>The shared apply function (U1-18, #165): bounds enforced, 820-byte round trips, every other byte kept.</summary>
public sealed class ApplyTests
{
    [Fact]
    public void Apply_GivenEveryFieldAtItsMinimumAndMaximum_ShouldWriteOnlyThatWord()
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
    public void Apply_GivenReadiedFieldsAtTheirLimits_ShouldWriteThemWhenTheItemIsOwned()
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
    public void Apply_GivenEveryFieldTogether_ShouldKeepEveryOtherByteIncludingNameSeedAndObjectTable()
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
    public void Apply_GivenAValueOneOutsideTheRange_ShouldRejectAndChangeNothing()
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
    public void Apply_GivenAFieldThatIsNotOffered_ShouldRejectAndChangeNothing(string id)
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
    public void Apply_GivenHitPointsAndGems_ShouldWriteTheirWordsAndKeepEveryOtherByte()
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
    public void Apply_GivenHitPointsOrGemsOutOfRange_ShouldRejectAndChangeNothing(string id, int value)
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
    public void Apply_GivenOneBadValueAmongGoodOnes_ShouldRejectTheWholeEdit()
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
    public void Apply_GivenAReadiedItemTheCharacterDoesNotOwn_ShouldRejectUnlessItIsOwnedInTheSameEdit()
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
    public void Apply_GivenTakingTheLastOfTheReadiedItem_ShouldRejectButHandsAreAlwaysOwned()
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
    public void Apply_GivenARecordThatAlreadyReadiesAnUnownedItem_ShouldNotRefuseAnUnrelatedChange()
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
    public void Apply_GivenAPlayerRecord_ShouldReturnAnEditedCopyAndLeaveTheSourceAlone()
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
}
