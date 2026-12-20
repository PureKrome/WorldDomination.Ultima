using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class KeyReaderTests
{
    private readonly GameSpeed _speed = new();
    private readonly KeyReader _reader;

    public KeyReaderTests() => _reader = new KeyReader(_speed);

    [Fact]
    public void Read_NothingPressed_ReturnsNoKey()
    {
        // Act and assert.
        _reader.Read().ShouldBeNull();
    }

    [Theory]
    [InlineData(BiosKeys.Up, KeyReader.North)]
    [InlineData(BiosKeys.Down, KeyReader.South)]
    [InlineData(BiosKeys.Right, KeyReader.East)]
    [InlineData(BiosKeys.Left, KeyReader.West)]
    public void Read_ArrowKey_ReturnsTheDirectionCodeOfTheOriginalsTable(ushort arrow, byte code)
    {
        // Arrange.
        _reader.Enqueue(arrow);

        // Act.
        byte? key = _reader.Read();

        // Assert.
        key.ShouldBe(code);
    }

    [Fact]
    public void Read_ArrowCodesAreTheInitialValuesOfTheDirectionVariables()
    {
        // Assert: DS:026e-0271 hold 0e 19 05 17.
        new[] { KeyReader.North, KeyReader.South, KeyReader.East, KeyReader.West }.ShouldBe(new byte[] { 0x0e, 0x19, 0x05, 0x17 });
    }

    [Fact]
    public void Read_LowerCaseLetter_IsUpperCased()
    {
        // Arrange.
        _reader.Enqueue(BiosKeys.Character('p'));

        // Act and assert.
        _reader.Read().ShouldBe((byte)'P');
    }

    [Fact]
    public void Read_NonLetters_AreReturnedAsTyped()
    {
        // Arrange.
        _reader.Enqueue(BiosKeys.Escape);
        _reader.Enqueue(BiosKeys.Character('{'));

        // Act and assert: the first key clears the buffer, so the second is lost.
        _reader.Read().ShouldBe(BootSession.Escape);
        _reader.Read().ShouldBeNull();
    }

    [Fact]
    public void Read_AKey_DropsEveryOtherKeyWaiting()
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
    public void Read_CtrlENW_ReturnKeyZeroWithoutClearingTheBuffer(ushort key)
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
    public void Read_CtrlS_FlipsTheSoundFlagAndReturnsNoKey()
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
    public void Read_CtrlRightAndLeft_ChangeTheSpeedAndReturnNoKey()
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
    public void Read_CtrlRightAtTheStartSpeed_DoesNotCrashOrMove()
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
    public void Read_OtherExtendedKey_ReturnsKeyZero()
    {
        // Arrange: Home (scan code 0x47, no ASCII).
        _reader.Enqueue(0x4700);

        // Act and assert.
        _reader.Read().ShouldBe((byte)0);
    }

    [Fact]
    public void Enqueue_PastFifteenKeys_LosesTheRest()
    {
        // Arrange: only the first of the buffered keys is ever read, so count by clearing between reads of Ctrl+E (which does not clear).
        for (int i = 0; i < KeyReader.BufferSize + 5; i++)
        {
            _reader.Enqueue(0x1205);
        }

        // Act.
        int count = 0;
        while (_reader.Read() is not null)
        {
            count++;
        }

        // Assert.
        count.ShouldBe(KeyReader.BufferSize);
    }

    [Fact]
    public void Clear_EmptiesTheBuffer()
    {
        // Arrange.
        _reader.Enqueue(0x1205);

        // Act.
        _reader.Clear();

        // Assert.
        _reader.Read().ShouldBeNull();
    }
}
