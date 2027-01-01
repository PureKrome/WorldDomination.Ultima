using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</summary>
public sealed class PollReadyClassTests
{
    [Fact]
    public void PollReadyClass_GivenNoKeyIsPressed_ShouldTimeOutOnThe1500thEmptyPoll()
    {
        // Arrange. 4161 returns 0 after 1,500 polls; StartReadyPrompt restarts the count.
        var encounter = Begin(new(4, 4), new(7, 7), 800);
        encounter.StartReadyPrompt();
        for (int poll = 1; poll < 1500; poll++)
        {
            encounter.PollReadyClass().ShouldBeFalse();
        }

        // Act.
        bool timedOut = encounter.PollReadyClass();
        encounter.StartReadyPrompt();
        bool afterRestart = encounter.PollReadyClass();

        // Assert.
        timedOut.ShouldBeTrue();
        afterRestart.ShouldBeFalse();
    }
}
