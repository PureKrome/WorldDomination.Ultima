namespace WorldDomination.Ultima.Launcher.DomainTests.Flow.LauncherFlowTests;

public sealed class OpenOptionsTests
{
    [Fact]
    public void OpenOptions_GivenTheMenuIsSkipped_ShouldStillOpenTheMenu()
    {
        // Arrange.
        var flow = new LauncherFlow(_ => true);

        // Act and assert.
        flow.OpenOptions("ultima1").ShouldBe(FlowStep.OptionsMenu);
        flow.CloseMenu().ShouldBe(FlowStep.GameList);
    }
}
