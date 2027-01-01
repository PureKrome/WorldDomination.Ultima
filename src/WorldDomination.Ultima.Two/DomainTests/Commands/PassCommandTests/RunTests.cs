namespace WorldDomination.Ultima.Two.DomainTests.Commands.PassCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenNoInput_ShouldPrintPassAndEndWithoutABeep()
    {
        // Act.
        var result = PassCommand.Run();

        // Assert.
        result.ShouldBe(new CommandResult("PASS", CommandEnd.Completed));
    }
}
