using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class LauncherFlowTests
{
    [Fact]
    public void Choose_MenuNotSkipped_OpensTheOptionsMenuThenStartsFromIt()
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
    public void Choose_MenuSkipped_StartsStraightAway()
    {
        // Arrange.
        var flow = new LauncherFlow(id => id == "ultima1");

        // Act and assert.
        flow.Choose("ultima1").ShouldBe(FlowStep.Starting);
        flow.Finish().ShouldBe(FlowStep.GameList);
    }

    [Fact]
    public void OpenOptions_MenuSkipped_StillOpensTheMenu()
    {
        // Arrange.
        var flow = new LauncherFlow(_ => true);

        // Act and assert.
        flow.OpenOptions("ultima1").ShouldBe(FlowStep.OptionsMenu);
        flow.CloseMenu().ShouldBe(FlowStep.GameList);
    }

    [Fact]
    public void Choose_ReadsTheSkipFlagEachTime()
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

    [Fact]
    public void OutOfOrderCalls_Throw()
    {
        // Arrange.
        var flow = new LauncherFlow(_ => false);

        // Act and assert.
        Should.Throw<InvalidOperationException>(() => flow.StartFromMenu());
        Should.Throw<InvalidOperationException>(() => flow.CloseMenu());
        Should.Throw<InvalidOperationException>(() => flow.Finish());
        flow.Choose("ultima1");
        Should.Throw<InvalidOperationException>(() => flow.Choose("ultima1"));
        Should.Throw<InvalidOperationException>(() => flow.OpenOptions("ultima1"));
        Should.Throw<InvalidOperationException>(() => flow.Finish());
    }
}
