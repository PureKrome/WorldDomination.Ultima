namespace WorldDomination.Ultima.Two.DomainTests.Commands.YellSessionTests;

public sealed class AnswerTests
{
    [Fact]
    public void Answer_GivenKeysUntilReturn_ShouldEchoEachKey()
    {
        // Arrange.
        var session = YellSession.Start();

        // Act.
        session.Answer((byte)'H');
        session.Answer((byte)'I');
        bool doneBefore = session.Done;
        session.Answer(0x0d);

        // Assert.
        session.TakeText().ShouldBe("YELL WHAT?\nHI\n");
        doneBefore.ShouldBeFalse();
        session.Done.ShouldBeTrue();
    }

    [Fact]
    public void Answer_GivenKeysAfterReturn_ShouldIgnoreThem()
    {
        // Arrange.
        var session = YellSession.Start();
        session.Answer(0x0d);
        session.TakeText();

        // Act.
        session.Answer((byte)'X');

        // Assert.
        session.TakeText().ShouldBeEmpty();
    }

    [Fact]
    public void Answer_GivenAHighBitAndALineFeed_ShouldMaskTheHighBitAndStartANewLineWithoutEnding()
    {
        // Arrange.
        var session = YellSession.Start();
        session.TakeText();

        // Act: 0xc1 prints as 'A' (put_char masks bit 7); 0x0a is a new line but only 0x0d ends the command.
        session.Answer(0xc1);
        session.Answer(0x0a);

        // Assert.
        session.TakeText().ShouldBe("A\n");
        session.Done.ShouldBeFalse();
    }
}
