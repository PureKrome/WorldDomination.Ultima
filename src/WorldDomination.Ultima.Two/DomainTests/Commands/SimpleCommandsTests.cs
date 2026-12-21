using WorldDomination.Ultima.Two.Domain.Commands;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class SimpleCommandsTests
{
    [Fact]
    public void Pass_PrintsPassAndEndsWithoutBeep()
    {
        // Act.
        var result = PassCommand.Run();

        // Assert.
        result.ShouldBe(new CommandResult("PASS", CommandEnd.Completed));
    }

    [Fact]
    public void Hyperspace_PrintsHyperWhatAndEndsWithoutBeep()
    {
        // Act.
        var result = HyperspaceCommand.Run();

        // Assert.
        result.ShouldBe(new CommandResult("HYPER WHAT?", CommandEnd.Completed));
    }

    [Fact]
    public void Jump_PrintsWheeAndEndsWithoutBeep()
    {
        // Act.
        var result = JumpCommand.Run();

        // Assert.
        result.ShouldBe(new CommandResult("JUMP...WHEE...", CommandEnd.Completed));
    }

    [Fact]
    public void Yell_EchoesEachKeyUntilReturn()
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
    public void Yell_AfterReturn_IgnoresKeys()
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
    public void Yell_HighBitIsMaskedAndLineFeedIsANewLineThatDoesNotEnd()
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
