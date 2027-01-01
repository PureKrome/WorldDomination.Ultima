namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class FinishMondainCommandTests : InputRouterTestsBase
{
    [Fact]
    public void FinishMondainCommand_GivenTheZtatsAction_ShouldShowTheStatsScreens()
    {
        // Arrange.
        var (host, router) = Mondain();
        host.Mondain!.Ztats();

        // Act.
        router.FinishMondainCommand(MondainAction.Ztats);

        // Assert.
        router.MondainStats.ShouldBeSameAs(host.Mondain.Stats);
        router.MondainStatsPage.ShouldBe(0);
    }
}
