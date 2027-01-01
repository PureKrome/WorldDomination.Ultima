namespace WorldDomination.Ultima.Two.DomainTests.Commands.HyperspaceCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenNoInput_ShouldPrintHyperWhatAndEndWithoutABeep()
    {
        // Act.
        var result = HyperspaceCommand.Run();

        // Assert.
        result.ShouldBe(new CommandResult("HYPER WHAT?", CommandEnd.Completed));
    }
}
