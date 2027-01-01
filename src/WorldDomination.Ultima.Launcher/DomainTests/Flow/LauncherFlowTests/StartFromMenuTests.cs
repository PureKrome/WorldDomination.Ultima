namespace WorldDomination.Ultima.Launcher.DomainTests.Flow.LauncherFlowTests;

public sealed class StartFromMenuTests
{
    [Fact]
    public void StartFromMenu_GivenCallsOutOfOrder_ShouldThrowInvalidOperationException()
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
