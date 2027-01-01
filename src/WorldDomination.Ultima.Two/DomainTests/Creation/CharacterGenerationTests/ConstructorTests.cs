namespace WorldDomination.Ultima.Two.DomainTests.Creation.CharacterGenerationTests;

public sealed class ConstructorTests : CharacterGenerationTestsBase
{
    [Fact]
    public void Constructor_GivenANewForm_ShouldDrawTheOriginalScreen()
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
    public void Constructor_GivenARecordWithStrayBytes_ShouldKeepThemInTheSavedRecord()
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
    public void Constructor_GivenNullArguments_ShouldThrow()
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
