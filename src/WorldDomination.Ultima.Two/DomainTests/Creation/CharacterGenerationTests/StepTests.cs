namespace WorldDomination.Ultima.Two.DomainTests.Creation.CharacterGenerationTests;

public sealed class StepTests : CharacterGenerationTestsBase
{
    [Fact]
    public void Step_GivenAValidStat_ShouldEchoAndLowerThePoints()
    {
        // Arrange.
        var form = NewForm();

        // Act.
        Type(form, "25");

        // Assert.
        form.PointsLeft.ShouldBe((byte)0x65);
        form.StatIndex.ShouldBe(1);
        _screen.RowText(4).Substring(26, 2).ShouldBe("25");
        _screen.RowText(2).Substring(33, 2).ShouldBe("65");
        _screen.Row.ShouldBe(5);
        _screen.Column.ShouldBe(26);
        form.RecordBytes[StatOffset].ShouldBe((byte)0x25);
    }

    [Fact]
    public void Step_GivenNonDigitKeys_ShouldIgnoreThemWithoutEcho()
    {
        // Arrange.
        var form = NewForm();

        // Act.
        Type(form, "AX 2");

        // Assert.
        _screen.RowText(4).Substring(26, 2).ShouldBe("2 ");
        form.PointsLeft.ShouldBe(CharacterGeneration.StartingPoints);
    }

    [Theory]
    [InlineData("09")]
    [InlineData("00")]
    [InlineData("91")]
    public void Step_GivenAStatBelowTenOrAbovePoints_ShouldRestartTheForm(string digits)
    {
        // Arrange.
        var form = NewForm();
        Type(form, "20");

        // Act.
        Type(form, digits);

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Stats);
        form.StatIndex.ShouldBe(0);
        form.PointsLeft.ShouldBe(CharacterGeneration.StartingPoints);
        _screen.RowText(2).Substring(33, 2).ShouldBe("90");
        _screen.RowText(4).Substring(26, 2).ShouldBe("  ");
    }

    [Fact]
    public void Step_GivenAStatEqualToThePointsLeft_ShouldAcceptIt()
    {
        // Arrange.
        var form = NewForm();

        // Act.
        Type(form, "90");

        // Assert.
        form.PointsLeft.ShouldBe((byte)0x00);
        form.StatIndex.ShouldBe(1);
    }

    [Fact]
    public void Step_GivenAStatMoreThanRemaining_ShouldRestartFromTheFirstStat()
    {
        // Arrange.
        var form = NewForm();
        Type(form, "4040");

        // Act.
        Type(form, "20");

        // Assert.
        form.StatIndex.ShouldBe(0);
        form.PointsLeft.ShouldBe(CharacterGeneration.StartingPoints);
    }

    [Fact]
    public void Step_GivenSixStats_ShouldMoveToTheSexStep()
    {
        // Arrange and act.
        var form = ToSex();

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Sex);
        form.PointsLeft.ShouldBe((byte)0x00);
        _screen.Column.ShouldBe(20);
        _screen.Row.ShouldBe(11);
    }

    [Fact]
    public void Step_GivenMale_ShouldPrintMaleAndAddFiveToStrength()
    {
        // Arrange.
        var form = ToSex();

        // Act.
        form.Step((byte)'X');
        form.Step((byte)'M');

        // Assert.
        _screen.RowText(11).Substring(20, 4).ShouldBe("MALE");
        _screen.RowText(4).Substring(26, 2).ShouldBe("25");
        form.RecordBytes[SexOffset].ShouldBe((byte)'M');
        form.Phase.ShouldBe(CreationPhase.Race);
        _screen.Column.ShouldBe(20);
        _screen.Row.ShouldBe(12);
    }

    [Fact]
    public void Step_GivenFemale_ShouldPrintFemaleAndAddTenToCharisma()
    {
        // Arrange.
        var form = ToSex();

        // Act.
        form.Step((byte)'F');

        // Assert.
        _screen.RowText(11).Substring(20, 6).ShouldBe("FEMALE");
        _screen.RowText(7).Substring(26, 2).ShouldBe("20");
        form.RecordBytes[SexOffset].ShouldBe((byte)'F');
    }

    [Theory]
    [InlineData('1', "HUMAN", 9, "20")]
    [InlineData('2', "ELF", 5, "25")]
    [InlineData('3', "DWARF", 4, "30")]
    [InlineData('4', "HOBBIT", 8, "25")]
    public void Step_GivenARace_ShouldPrintTheNameAndAddItsBonus(char key, string name, int row, string stat)
    {
        // Arrange.
        var form = ToSex();
        form.Step((byte)'M');

        // Act.
        form.Step((byte)key);

        // Assert.
        _screen.RowText(12).Substring(20, name.Length).ShouldBe(name);
        _screen.RowText(row).Substring(26, 2).ShouldBe(stat);
        form.RecordBytes[RaceOffset].ShouldBe((byte)(key - '1'));
        form.Phase.ShouldBe(CreationPhase.Class);
    }

    [Fact]
    public void Step_GivenAWrongRaceKey_ShouldWaitAgain()
    {
        // Arrange.
        var form = ToSex();
        form.Step((byte)'M');

        // Act.
        form.Step((byte)'9');

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Race);
        _screen.Column.ShouldBe(20);
        _screen.Row.ShouldBe(12);
    }

    [Theory]
    [InlineData('1', "FIGHTER", 4, "40")]
    [InlineData('2', "CLERIC", 8, "25")]
    [InlineData('3', "WIZARD", 9, "25")]
    [InlineData('4', "THIEF", 5, "35")]
    public void Step_GivenAClass_ShouldPrintTheNameAndAddItsBonus(char key, string name, int row, string stat)
    {
        // Arrange.
        var form = ToSex();
        form.Step((byte)'M');
        form.Step((byte)'2');

        // Act.
        form.Step((byte)key);

        // Assert.
        _screen.RowText(13).Substring(20, name.Length).ShouldBe(name);
        _screen.RowText(row).Substring(26, 2).ShouldBe(stat);
        form.RecordBytes[ClassOffset].ShouldBe((byte)(key - '1'));
        form.Phase.ShouldBe(CreationPhase.Name);
    }

    [Fact]
    public void Step_GivenAWrongClassKey_ShouldSubtractTheRaceBaseAgainEveryTime()
    {
        // Arrange.
        var form = ToSex();
        form.Step((byte)'M');
        form.Step((byte)'2');

        // Act.
        form.Step((byte)'9');
        form.Step((byte)'0');
        byte afterTwo = form.RecordBytes[RaceOffset];
        form.Step((byte)'1');

        // Assert.
        afterTwo.ShouldBe(unchecked((byte)(1 - (2 * 0x31))));
        form.RecordBytes[RaceOffset].ShouldBe(unchecked((byte)(1 - (2 * 0x31))));
        form.Phase.ShouldBe(CreationPhase.Name);
    }

    [Fact]
    public void Step_GivenAWrongClassKeyWithTheFixRaceShiftSetting_ShouldLeaveTheRaceByteAlone()
    {
        // Arrange.
        var form = new CharacterGeneration(PlayerRecord.Empty, _speed, _screen, new OriginalBugs { FixRaceShift = true });
        Type(form, "202010101515M2");

        // Act.
        form.Step((byte)'9');
        form.Step((byte)'0');
        form.Step((byte)'1');

        // Assert.
        form.RecordBytes[RaceOffset].ShouldBe((byte)1);
        form.Phase.ShouldBe(CreationPhase.Name);
    }

    [Fact]
    public void Step_GivenBackspaceThenEnterWithTheFixNameFirstByteSetting_ShouldClearByteZero()
    {
        // Arrange.
        var form = new CharacterGeneration(PlayerRecord.Empty, _speed, _screen, new OriginalBugs { FixNameFirstByte = true });
        Type(form, "202010101515M11ABC");
        form.Step(CharacterGeneration.Backspace);

        // Act.
        form.Step(CharacterGeneration.Enter);

        // Assert.
        form.RecordBytes[NameOffset..3].ShouldBe([(byte)0, 0, 0]);
    }

    [Fact]
    public void Step_GivenANameAtTheNameStep_ShouldEchoAndStoreKeys()
    {
        // Arrange.
        var form = ToName();

        // Act.
        Type(form, "HERO");
        form.Step(CharacterGeneration.Enter);

        // Assert.
        _screen.RowText(14).Substring(20, 4).ShouldBe("HERO");
        form.RecordBytes[NameOffset..4].ShouldBe("HERO"u8.ToArray());
        form.Phase.ShouldBe(CreationPhase.Confirm);
        _screen.Column.ShouldBe(29);
        _screen.Row.ShouldBe(16);
    }

    [Fact]
    public void Step_GivenTwelveNameKeys_ShouldEndTheNameWithoutEnter()
    {
        // Arrange.
        var form = ToName();

        // Act.
        Type(form, "ABCDEFGHIJKL");

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Confirm);
        form.RecordBytes[NameOffset..12].ShouldBe("ABCDEFGHIJKL"u8.ToArray());
        form.RecordBytes[12].ShouldBe((byte)0);
    }

    [Fact]
    public void Step_GivenBackspaceInTheName_ShouldBlankTheFieldAndRestartIt()
    {
        // Arrange.
        var form = ToName();
        Type(form, "ABC");

        // Act.
        form.Step(CharacterGeneration.Backspace);
        Type(form, "XY");
        form.Step(CharacterGeneration.Enter);

        // Assert.
        _screen.RowText(14).Substring(20, 15).ShouldBe("XY".PadRight(15));
        form.RecordBytes[NameOffset..4].ShouldBe([(byte)'X', (byte)'Y', 0, 0]);
    }

    [Fact]
    public void Step_GivenBackspaceThenEnter_ShouldKeepTheEarlierNamesFirstCharacterBecauseByteZeroIsNotCleared()
    {
        // Arrange.
        var form = ToName();
        Type(form, "ABC");

        // Act.
        form.Step(CharacterGeneration.Backspace);
        form.Step(CharacterGeneration.Enter);

        // Assert.
        form.RecordBytes[NameOffset..3].ShouldBe([(byte)'A', 0, 0]);
    }

    [Fact]
    public void Step_GivenAnyOtherConfirmKey_ShouldEchoAndAskAgain()
    {
        // Arrange.
        var form = ToConfirm();

        // Act.
        form.Step((byte)'Q');

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Confirm);
        _screen.RowText(16).Substring(29, 1).ShouldBe("Q");
        _screen.Column.ShouldBe(29);
        _screen.Row.ShouldBe(16);
    }

    [Fact]
    public void Step_GivenNoAtTheConfirmation_ShouldStartTheFormOver()
    {
        // Arrange.
        var form = ToConfirm();

        // Act.
        form.Step((byte)'N');

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Stats);
        form.PointsLeft.ShouldBe(CharacterGeneration.StartingPoints);
        form.Saved.ShouldBeNull();
        _screen.RowText(14).Substring(20, 4).ShouldBe("    ");
    }

    [Fact]
    public void Step_GivenYesAtTheConfirmation_ShouldBuildTheFaithfulRecord()
    {
        // Arrange.
        _speed.Value = 0x1234;
        var form = ToConfirm();

        // Act.
        form.Step((byte)'Y');

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Saved);
        var bytes = form.Saved.ShouldNotBeNull().ToBytes();
        bytes[NameOffset..4].ShouldBe("HERO"u8.ToArray());
        bytes[SexOffset].ShouldBe((byte)'M');
        bytes[ClassOffset].ShouldBe((byte)0);
        bytes[RaceOffset].ShouldBe((byte)0);
        bytes[EraOffset].ShouldBe((byte)2);
        bytes[StatOffset..(StatOffset + 6)].ShouldBe([0x40, 0x20, 0x10, 0x10, 0x15, 0x20]);
        bytes[0x1b].ShouldBe((byte)4);
        bytes[0x1d].ShouldBe((byte)4);
        bytes[0x22].ShouldBe((byte)4);
        bytes[0x24].ShouldBe((byte)0x14);
        bytes[0x25].ShouldBe((byte)0x14);
        bytes[0x3e].ShouldBe((byte)0x34);
        bytes[0x3f].ShouldBe((byte)0x12);
        bytes.Length.ShouldBe(PlayerRecord.RecordSize);
    }

    [Fact]
    public void Step_GivenTheFormIsSaved_ShouldIgnoreKeys()
    {
        // Arrange.
        var form = ToConfirm();
        form.Step((byte)'Y');

        // Act.
        form.Step((byte)'N');

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Saved);
    }
}
