using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Creation;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class CharacterGenerationTests
{
    private const int NameOffset = 0x00;
    private const int SexOffset = 0x10;
    private const int ClassOffset = 0x11;
    private const int RaceOffset = 0x12;
    private const int EraOffset = 0x13;
    private const int StatOffset = 0x15;

    private readonly TextScreen _screen = new();
    private readonly GameSpeed _speed = new();

    private CharacterGeneration NewForm(PlayerRecord? blank = null) => new(blank ?? PlayerRecord.Empty, _speed, _screen);

    private static void Type(CharacterGeneration form, string keys)
    {
        foreach (char c in keys)
        {
            form.Step((byte)c);
        }
    }

    [Fact]
    public void Constructor_NewForm_DrawsTheOriginalScreen()
    {
        // Arrange and act.
        _ = NewForm();

        // Assert.
        _screen.RowText(0).ShouldStartWith("          PLAYER GENERATION :");
        _screen.RowText(2).ShouldStartWith("     POINTS LEFT TO DISTRIBUTE : 90");
        _screen.RowText(4).ShouldStartWith("           STRENGTH.......");
        _screen.RowText(5).ShouldStartWith("           AGILITY........");
        _screen.RowText(6).ShouldStartWith("           STAMINA........");
        _screen.RowText(7).ShouldStartWith("           CHARISMA.......");
        _screen.RowText(8).ShouldStartWith("           WISDOM.........");
        _screen.RowText(9).ShouldStartWith("           INTELLIGENCE...");
        _screen.RowText(11).ShouldStartWith("                M/F-");
        _screen.RowText(12).ShouldStartWith("               RACE-");
        _screen.RowText(13).ShouldStartWith("               TYPE-");
        _screen.RowText(14).ShouldStartWith("               NAME-");
        _screen.RowText(16).ShouldStartWith("          SATISFACTORY (Y/N)-");
        _screen.RowText(18).ShouldStartWith("        RACES:         TYPES:");
        _screen.RowText(19).ShouldStartWith("         1-HUMAN        1-FIGHTER");
        _screen.RowText(22).ShouldStartWith("         4-HOBBIT       4-THIEF");
        _screen.AttributeAt(33, 2).ShouldBe(TextScreen.NumberAttribute);
        _screen.AttributeAt(0, 4).ShouldBe(TextScreen.WhiteAttribute);
        _screen.Column.ShouldBe(26);
        _screen.Row.ShouldBe(4);
    }

    [Fact]
    public void Step_ValidStat_EchoesAndLowersThePoints()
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
    public void Step_NonDigitKeys_AreIgnoredWithoutEcho()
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
    public void Step_StatBelowTenOrAbovePoints_RestartsTheForm(string digits)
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
    public void Step_StatEqualToThePointsLeft_IsAccepted()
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
    public void Step_StatMoreThanRemaining_RestartsFromTheFirstStat()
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

    private CharacterGeneration ToSex()
    {
        var form = NewForm();
        Type(form, "202010101515");
        return form;
    }

    [Fact]
    public void Step_SixStats_MoveToTheSexStep()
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
    public void Step_Male_PrintsMaleAndAddsFiveToStrength()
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
    public void Step_Female_PrintsFemaleAndAddsTenToCharisma()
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
    public void Step_Race_PrintsTheNameAndAddsItsBonus(char key, string name, int row, string stat)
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
    public void Step_WrongRaceKey_WaitsAgain()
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
    public void Step_Class_PrintsTheNameAndAddsItsBonus(char key, string name, int row, string stat)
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
    public void Step_WrongClassKey_SubtractsTheRaceBaseAgainEveryTime()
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
    public void Step_WrongClassKeyWithTheFixRaceShiftSetting_LeavesTheRaceByteAlone()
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
    public void Step_BackspaceThenEnterWithTheFixNameFirstByteSetting_ClearsByteZero()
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
    public void Faithful_Default_HasEverySwitchOff()
    {
        // Arrange and act.
        var bugs = OriginalBugs.Faithful;

        // Assert.
        bugs.FixRaceShift.ShouldBeFalse();
        bugs.FixNameFirstByte.ShouldBeFalse();
    }

    private CharacterGeneration ToName()
    {
        var form = ToSex();
        Type(form, "M11");
        return form;
    }

    [Fact]
    public void Step_NameAtTheNameStep_EchoesAndStoresKeys()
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
    public void Step_TwelveNameKeys_EndTheNameWithoutEnter()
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
    public void Step_BackspaceInTheName_BlanksTheFieldAndRestartsIt()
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
    public void Step_BackspaceThenEnter_KeepsTheFirstCharacterOfTheEarlierNameBecauseByteZeroIsNotCleared()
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

    private CharacterGeneration ToConfirm()
    {
        var form = ToName();
        Type(form, "HERO");
        form.Step(CharacterGeneration.Enter);
        return form;
    }

    [Fact]
    public void Step_AnyOtherConfirmKey_EchoesAndAsksAgain()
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
    public void Step_No_StartsTheFormOver()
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
    public void Step_Yes_BuildsTheFaithfulRecord()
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
    public void Step_AfterSaved_IgnoresKeys()
    {
        // Arrange.
        var form = ToConfirm();
        form.Step((byte)'Y');

        // Act.
        form.Step((byte)'N');

        // Assert.
        form.Phase.ShouldBe(CreationPhase.Saved);
    }

    [Fact]
    public void Constructor_RecordWithStrayBytes_KeepsThemInTheSavedRecord()
    {
        // Arrange.
        var bytes = new byte[PlayerRecord.RecordSize];
        bytes[0xf0] = 0x77;
        PlayerRecord.TryRead(bytes, out var blank);
        var form = NewForm(blank);
        Type(form, "202010101515M11HERO");
        form.Step(CharacterGeneration.Enter);

        // Act.
        form.Step((byte)'Y');

        // Assert.
        form.Saved.ShouldNotBeNull().ToBytes()[0xf0].ShouldBe((byte)0x77);
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        // Arrange and act.
        var blank = Record.Exception(() => new CharacterGeneration(null!, _speed, _screen));
        var speed = Record.Exception(() => new CharacterGeneration(PlayerRecord.Empty, null!, _screen));
        var screen = Record.Exception(() => new CharacterGeneration(PlayerRecord.Empty, _speed, null!));

        // Assert.
        blank.ShouldBeOfType<ArgumentNullException>();
        speed.ShouldBeOfType<ArgumentNullException>();
        screen.ShouldBeOfType<ArgumentNullException>();
    }
}
