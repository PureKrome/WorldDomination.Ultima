using System.Text;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

/// <summary>The launcher's Ultima II character editor: the field table, BCD reads and writes, the name and the checks (docs/ultima2/formats.md, "Player record").</summary>
public sealed class PlayerEditorTests
{
    private static byte[] Record()
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        Encoding.ASCII.GetBytes("AVATAR").CopyTo(bytes, 0);
        bytes[0x0c] = 0x77; // Bytes no field edits: they must survive.
        bytes[0x10] = (byte)'M';
        bytes[0x15] = 0x25;
        bytes[0x1b] = 0x04;
        bytes[0x1c] = 0x37;
        bytes[0x1d] = 0x12;
        bytes[0x1e] = 0x34;
        bytes[0x1f] = 0x56;
        bytes[0x22] = 0x04;
        bytes[0x42] = 0x02;
        bytes[0xfe] = 0xab;
        return bytes;
    }

    private static byte[] Apply(byte[] record, PlayerEdit edit) =>
        PlayerEditor.Apply(record, edit).ShouldBeOfType<PlayerEditResult.Applied>().Record;

    [Fact]
    public void Read_TwoByteBcd_IsReadHighByteFirst()
    {
        // Arrange and act and assert.
        PlayerEditor.Read(Record(), PlayerFields.Find("hp")!).ShouldBe(437);
        PlayerEditor.Read(Record(), PlayerFields.Find("food")!).ShouldBe(1234);
        PlayerEditor.Read(Record(), PlayerFields.Find("gold")!).ShouldBe(400);
        PlayerEditor.Read(Record(), PlayerFields.Find("strength")!).ShouldBe(25);
        PlayerEditor.Read(Record(), PlayerFields.Find("sex")!).ShouldBe(0);
    }

    [Fact]
    public void Read_InvalidBcdDigit_CountsAsNine()
    {
        // Arrange.
        var record = Record();
        record[0x15] = 0xfa;

        // Act and assert.
        PlayerEditor.Read(record, PlayerFields.Find("strength")!).ShouldBe(99);
    }

    [Fact]
    public void Apply_Changes_WriteOnlyTheEditedBytes()
    {
        // Arrange.
        var record = Record();
        var edit = PlayerEdit.Empty.With("gold", 9999).With("food", 505).With("sex", 1).With("class", 2).With("race", 3).With("item.7", 1);

        // Act.
        var result = Apply(record, edit);

        // Assert: the edited bytes changed (food keeps its third byte), nothing else did.
        result[0x22].ShouldBe((byte)0x99);
        result[0x23].ShouldBe((byte)0x99);
        result[0x1d].ShouldBe((byte)0x05);
        result[0x1e].ShouldBe((byte)0x05);
        result[0x1f].ShouldBe((byte)0x56);
        result[0x10].ShouldBe((byte)'F');
        result[0x11].ShouldBe((byte)2);
        result[0x12].ShouldBe((byte)3);
        result[0xa7].ShouldBe((byte)1);
        var changed = Enumerable.Range(0, PlayerRecord.RecordSize).Where(i => result[i] != record[i]).ToList();
        changed.ShouldBe([0x10, 0x11, 0x12, 0x1d, 0x1e, 0x22, 0x23, 0xa7]);
    }

    [Fact]
    public void Apply_DoesNotChangeTheRecordItWasGiven()
    {
        // Arrange.
        var record = Record();
        var before = (byte[])record.Clone();

        // Act.
        Apply(record, PlayerEdit.Empty.With("gold", 1));

        // Assert.
        record.ShouldBe(before);
    }

    [Theory]
    [InlineData("strength", 9)]
    [InlineData("strength", 100)]
    [InlineData("gold", 10000)]
    [InlineData("hp", 0)]
    [InlineData("food", 0)]
    [InlineData("race", 4)]
    [InlineData("sex", 2)]
    [InlineData("readied.weapon", 10)]
    [InlineData("item.0", -1)]
    public void Apply_OutOfRange_IsRejectedAndNamesTheField(string id, int value)
    {
        // Arrange and act.
        var result = PlayerEditor.Apply(Record(), PlayerEdit.Empty.With(id, value));

        // Assert.
        var rejected = result.ShouldBeOfType<PlayerEditResult.Rejected>();
        rejected.Errors.ShouldHaveSingleItem().ShouldContain(PlayerFields.Find(id)!.Label);
    }

    [Fact]
    public void Apply_UnknownField_IsRejected()
    {
        // Arrange and act.
        var result = PlayerEditor.Apply(Record(), PlayerEdit.Empty.With("position.x", 3));

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Rejected>().Errors.ShouldHaveSingleItem().ShouldContain("position.x");
    }

    [Fact]
    public void Apply_OneBadValue_ChangesNothing()
    {
        // Arrange and act.
        var result = PlayerEditor.Apply(Record(), PlayerEdit.Empty.With("gold", 5).With("strength", 3));

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Rejected>();
    }

    [Fact]
    public void Apply_ReadiedItemThatIsNotOwned_IsRejectedUntilItIsOwned()
    {
        // Arrange: weapon 2 (mace) is owned once; weapon 5 (sword) is not.
        var record = Record();
        record[0x16] = 0x99;

        // Act.
        var owned = Apply(record, PlayerEdit.Empty.With("readied.weapon", 2));
        var notOwned = PlayerEditor.Apply(record, PlayerEdit.Empty.With("readied.weapon", 5));
        var both = Apply(record, PlayerEdit.Empty.With("readied.weapon", 5).With("weapon.5", 1));

        // Assert.
        owned[0x2b].ShouldBe((byte)2);
        notOwned.ShouldBeOfType<PlayerEditResult.Rejected>().Errors.ShouldHaveSingleItem().ShouldContain("Sword");
        both[0x2b].ShouldBe((byte)5);
    }

    [Fact]
    public void Apply_ArmourTooHeavyForStrength_IsRejected_ButPlateFits25()
    {
        // Arrange: strength byte 0x25 = 37 (plain byte, as the game compares it): armour * 8 must be below it, so Plate (32) fits and Reflect (40) does not.
        var record = Record();
        record[0x64] = 1;
        record[0x65] = 1;

        // Act.
        var plate = PlayerEditor.Apply(record, PlayerEdit.Empty.With("readied.armour", 4));
        var reflect = PlayerEditor.Apply(record, PlayerEdit.Empty.With("readied.armour", 5));

        // Assert.
        plate.ShouldBeOfType<PlayerEditResult.Applied>();
        reflect.ShouldBeOfType<PlayerEditResult.Rejected>().Errors.ShouldHaveSingleItem().ShouldContain("more strength");
    }

    [Fact]
    public void Apply_WeaponTooHeavyForAgility_IsRejected()
    {
        // Arrange: agility byte 0x20 = 32: weapon * 8 must be below it, so Light sword (7 -> 56) does not fit and Axe (3 -> 24) does.
        var record = Record();
        record[0x16] = 0x20;
        record[0x47] = 1;
        record[0x43] = 1;

        // Act.
        var heavy = PlayerEditor.Apply(record, PlayerEdit.Empty.With("readied.weapon", 7));
        var light = PlayerEditor.Apply(record, PlayerEdit.Empty.With("readied.weapon", 3));

        // Assert.
        heavy.ShouldBeOfType<PlayerEditResult.Rejected>().Errors.ShouldHaveSingleItem().ShouldContain("more agility");
        light.ShouldBeOfType<PlayerEditResult.Applied>();
    }

    [Fact]
    public void Apply_NotOwnedAndTooHeavy_GivesBothSentences()
    {
        // Arrange: Reflect armour (5) is not owned and 40 is not below strength 37.
        var record = Record();

        // Act.
        var result = PlayerEditor.Apply(record, PlayerEdit.Empty.With("readied.armour", 5));

        // Assert.
        var errors = result.ShouldBeOfType<PlayerEditResult.Rejected>().Errors;
        errors.Count.ShouldBe(2);
        errors[0].ShouldContain("does not own");
        errors[1].ShouldContain("more strength");
    }

    [Fact]
    public void Apply_LoweringAgilityBelowTheReadiedWeapon_IsRejected_ButAnUntouchedOldViolationIsLeftAlone()
    {
        // Arrange: a character the game would not allow (quick sword, 72, with agility 32) is left alone by an unrelated edit.
        var record = Record();
        record[0x16] = 0x20;
        record[0x49] = 1;
        record[0x2b] = 9;

        // Act.
        var unrelated = PlayerEditor.Apply(record, PlayerEdit.Empty.With("gold", 5));
        var lowered = PlayerEditor.Apply(record, PlayerEdit.Empty.With("agility", 10));

        // Assert.
        unrelated.ShouldBeOfType<PlayerEditResult.Applied>();
        lowered.ShouldBeOfType<PlayerEditResult.Rejected>();
    }

        [Fact]
    public void Apply_ReadiedSpellWithNoCharges_IsAccepted()
    {
        // Arrange: M)agic stores any digit with no check (3ba9); only C)ast tests the charges.
        var record = Record();

        // Act.
        var result = Apply(record, PlayerEdit.Empty.With("readied.spell", 7));

        // Assert.
        result[0x2d].ShouldBe((byte)7);
        result[0x87].ShouldBe((byte)0);
    }

    [Fact]
    public void Apply_RemovingTheLastOwnedItem_WhileReadied_IsRejected()
    {
        // Arrange.
        var record = Record();
        record[0x2b] = 2;

        // Act.
        var result = PlayerEditor.Apply(record, PlayerEdit.Empty.With("weapon.2", 0));

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Rejected>();
    }

    [Fact]
    public void Apply_HandsSkinAndNoSpell_AreAlwaysReadiable()
    {
        // Arrange and act.
        var result = Apply(Record(), PlayerEdit.Empty.With("readied.weapon", 0).With("readied.armour", 0).With("readied.spell", 0));

        // Assert.
        result[0x2b].ShouldBe((byte)0);
    }

    [Fact]
    public void ApplyName_LowerCaseIsUpperCasedAndPaddedWithNul_LeavingTheNextFourBytes()
    {
        // Arrange and act.
        var result = Apply(Record(), PlayerEdit.Empty.WithName("lord british"));

        // Assert.
        PlayerEditor.ReadName(result).ShouldBe("LORD BRITISH");
        result[0x0c].ShouldBe((byte)0x77);

        // Act: a shorter name clears the old tail.
        var shorter = Apply(result, PlayerEdit.Empty.WithName("Ed"));

        // Assert.
        PlayerEditor.ReadName(shorter).ShouldBe("ED");
        shorter[2..12].ShouldAllBe(b => b == 0);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" X")]
    [InlineData("THIRTEEN CHARS")]
    [InlineData("TAB\there")]
    [InlineData("CAF\u00c9")]
    public void ApplyName_Illegal_IsRejected(string name)
    {
        // Arrange and act.
        var result = PlayerEditor.Apply(Record(), PlayerEdit.Empty.WithName(name));

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Rejected>();
    }

    [Fact]
    public void Apply_ShortRecord_Fails()
    {
        // Arrange and act and assert.
        PlayerEditor.Apply(new byte[10], PlayerEdit.Empty.With("gold", 1)).ShouldBeOfType<PlayerEditResult.Failed>();
    }

    [Fact]
    public void Fields_AreUniqueInsideTheRecordAndDoNotOverlap()
    {
        // Arrange.
        var ids = PlayerFields.All.Select(field => field.Id).ToList();
        var bytes = PlayerFields.All.SelectMany(field => Enumerable.Range(field.Offset, field.Bytes)).ToList();

        // Act and assert.
        ids.Distinct(StringComparer.OrdinalIgnoreCase).Count().ShouldBe(ids.Count);
        bytes.Distinct().Count().ShouldBe(bytes.Count);
        bytes.ShouldAllBe(offset => offset >= PlayerRecord.NameLength && offset < PlayerRecord.RecordSize);
        PlayerFields.All.Count(field => field.Group == PlayerFieldGroup.Items).ShouldBe(16);
    }

    [Fact]
    public void Fields_AnyValueInRange_RoundTripsThroughTheRecord()
    {
        // Arrange.
        foreach (var field in PlayerFields.All)
        {
            foreach (int value in new[] { field.Minimum, field.Maximum, (field.Minimum + field.Maximum) / 2 })
            {
                // Act.
                var result = PlayerEditor.Apply(Record(), PlayerEdit.Empty.With(field.Id, value));

                // Assert: readied items may need an owned count, which is a different rule.
                if (field.Readied == PlayerItemKind.None)
                {
                    PlayerEditor.Read(result.ShouldBeOfType<PlayerEditResult.Applied>().Record, field).ShouldBe(value, field.Id);
                }
            }
        }
    }
}
