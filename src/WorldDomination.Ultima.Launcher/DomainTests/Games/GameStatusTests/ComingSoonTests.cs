namespace WorldDomination.Ultima.Launcher.DomainTests.Games.GameStatusTests;

public sealed class ComingSoonTests
{
    [Fact]
    public void ComingSoon_GivenTheComingSoonStatus_ShouldNotStartAndHaveNoDetails()
    {
        // Arrange and act.
        var status = GameStatus.ComingSoon;

        // Assert.
        status.Summary.ShouldBe("Coming Soon");
        status.CanStart.ShouldBeFalse();
        status.Details.ShouldBeEmpty();
    }
}
