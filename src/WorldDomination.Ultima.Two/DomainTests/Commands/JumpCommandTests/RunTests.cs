namespace WorldDomination.Ultima.Two.DomainTests.Commands.JumpCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenNoInput_ShouldPrintWheeAndEndWithoutABeep()
    {
        // Act.
        var result = JumpCommand.Run();

        // Assert.
        result.ShouldBe(new CommandResult("JUMP...WHEE...", CommandEnd.Completed));
    }
}
