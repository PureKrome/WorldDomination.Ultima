namespace WorldDomination.Ultima.Launcher.DomainTests.Flow.LauncherFlowTests;

public sealed class ChooseTests
{
    [Fact]
    public void Choose_GivenTheMenuIsNotSkipped_ShouldOpenTheOptionsMenuThenStartFromIt()
    {
        // Arrange.
        var flow = new LauncherFlow(_ => false);

        // Act and assert.
        flow.Step.ShouldBe(FlowStep.GameList);
        flow.GameId.ShouldBeNull();
        flow.Choose("ultima1").ShouldBe(FlowStep.OptionsMenu);
        flow.GameId.ShouldBe("ultima1");
        flow.StartFromMenu().ShouldBe(FlowStep.Starting);
        flow.Finish().ShouldBe(FlowStep.GameList);
        flow.GameId.ShouldBeNull();
    }

    [Fact]
    public void Choose_GivenTheMenuIsSkipped_ShouldStartStraightAway()
    {
        // Arrange.
        var flow = new LauncherFlow(id => id == "ultima1");

        // Act and assert.
        flow.Choose("ultima1").ShouldBe(FlowStep.Starting);
        flow.Finish().ShouldBe(FlowStep.GameList);
    }

    [Fact]
    public void Choose_GivenTheSkipFlagChangesBetweenCalls_ShouldReadItEachTime()
    {
        // Arrange.
        bool skip = false;
        var flow = new LauncherFlow(_ => skip);
        flow.Choose("ultima1").ShouldBe(FlowStep.OptionsMenu);
        flow.CloseMenu();

        // Act.
        skip = true;

        // Assert.
        flow.Choose("ultima1").ShouldBe(FlowStep.Starting);
    }
}
