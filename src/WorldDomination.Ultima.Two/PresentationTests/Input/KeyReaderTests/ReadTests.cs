namespace WorldDomination.Ultima.Two.PresentationTests.Input.KeyReaderTests;

public sealed class ReadTests : KeyReaderTestsBase
{
    [Fact]
    public void Read_GivenNothingPressed_ShouldReturnNoKey()
    {
        // Act and assert.
        _reader.Read().ShouldBeNull();
    }

    [Theory]
    [InlineData(BiosKeys.Up, KeyReader.North)]
    [InlineData(BiosKeys.Down, KeyReader.South)]
    [InlineData(BiosKeys.Right, KeyReader.East)]
    [InlineData(BiosKeys.Left, KeyReader.West)]
    public void Read_GivenAnArrowKey_ShouldReturnTheDirectionCodeOfTheOriginalsTable(ushort arrow, byte code)
    {
        // Arrange.
        _reader.Enqueue(arrow);

        // Act.
        byte? key = _reader.Read();

        // Assert.
        key.ShouldBe(code);
    }

    [Fact]
    public void Read_GivenALowerCaseLetter_ShouldUpperCaseIt()
    {
        // Arrange.
        _reader.Enqueue(BiosKeys.Character('p'));

        // Act and assert.
        _reader.Read().ShouldBe((byte)'P');
    }

    [Fact]
    public void Read_GivenNonLetters_ShouldReturnThemAsTyped()
    {
        // Arrange.
        _reader.Enqueue(BiosKeys.Escape);
        _reader.Enqueue(BiosKeys.Character('{'));

        // Act and assert: the first key clears the buffer, so the second is lost.
        _reader.Read().ShouldBe(BootSession.Escape);
        _reader.Read().ShouldBeNull();
    }

    [Fact]
    public void Read_GivenAKeyWithOthersWaiting_ShouldDropEveryOtherKey()
    {
        // Arrange.
        _reader.Enqueue(BiosKeys.Character('A'));
        _reader.Enqueue(BiosKeys.Character('B'));
        _reader.Enqueue(BiosKeys.Character('C'));

        // Act.
        byte? first = _reader.Read();
        byte? second = _reader.Read();

        // Assert.
        first.ShouldBe((byte)'A');
        second.ShouldBeNull();
    }

    [Theory]
    [InlineData(0x1205)] // Ctrl+E.
    [InlineData(0x310e)] // Ctrl+N.
    [InlineData(0x1117)] // Ctrl+W.
    public void Read_GivenCtrlENW_ShouldReturnKeyZeroWithoutClearingTheBuffer(ushort key)
    {
        // Arrange.
        _reader.Enqueue(key);
        _reader.Enqueue(BiosKeys.Character('A'));

        // Act.
        byte? first = _reader.Read();
        byte? second = _reader.Read();

        // Assert.
        first.ShouldBe((byte)0);
        second.ShouldBe((byte)'A');
    }

    [Fact]
    public void Read_GivenCtrlS_ShouldFlipTheSoundFlagAndReturnNoKey()
    {
        // Arrange.
        _reader.Enqueue(BiosKeys.CtrlS);

        // Act.
        byte? key = _reader.Read();

        // Assert.
        key.ShouldBeNull();
        _reader.SoundOff.ShouldBeTrue();
        _reader.Enqueue(BiosKeys.CtrlS);
        _reader.Read();
        _reader.SoundOff.ShouldBeFalse();
    }

    [Fact]
    public void Read_GivenCtrlRightAndLeft_ShouldChangeTheSpeedAndReturnNoKey()
    {
        // Arrange.
        _speed.Value = 0x0a8a;

        // Act.
        _reader.Enqueue(BiosKeys.CtrlRight);
        byte? faster = _reader.Read();
        ushort afterFaster = _speed.Value;
        _reader.Enqueue(BiosKeys.CtrlLeft);
        byte? slower = _reader.Read();

        // Assert.
        faster.ShouldBeNull();
        slower.ShouldBeNull();
        afterFaster.ShouldBe((ushort)(0x0a8a - GameSpeed.Step));
        _speed.Value.ShouldBe((ushort)0x0a8a);
    }

    [Fact]
    public void Read_GivenCtrlRightAtTheStartSpeed_ShouldNotCrashOrMove()
    {
        // Arrange: the original stores 0xfeff here and crashes (bugs row 10); the port refuses the step.
        _speed.Reset();
        _reader.Enqueue(BiosKeys.CtrlRight);

        // Act.
        byte? key = _reader.Read();

        // Assert.
        key.ShouldBeNull();
        _speed.Value.ShouldBe(GameSpeed.ResetValue);
    }

    [Fact]
    public void Read_GivenAnotherExtendedKey_ShouldReturnKeyZero()
    {
        // Arrange: Home (scan code 0x47, no ASCII).
        _reader.Enqueue(0x4700);

        // Act and assert.
        _reader.Read().ShouldBe((byte)0);
    }
}
