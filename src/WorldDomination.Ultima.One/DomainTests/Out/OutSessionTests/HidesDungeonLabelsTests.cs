using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutStatsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>OUT Z)tats (bfe6, bee7, be74, bf22, bf3d, be9d) and the Ready menu (b9e2, ba63). Synthetic data only.</summary>
public sealed class HidesDungeonLabelsTests
{
    [Fact]
    public void HidesDungeonLabels_GivenZtatsAndReadyAreOpen_ShouldBeTrueButNotOtherwise()
    {
        // Arrange. ad9d and ad4d clear the Level and facing labels while the screens are up.
        var session = Start(Record());

        // Act.
        bool before = session.HidesDungeonLabels;
        _ = session.Interact('Z');
        bool ztats = session.HidesDungeonLabels;
        _ = session.Interact(' ');
        bool after = session.HidesDungeonLabels;

        // Assert.
        before.ShouldBeFalse();
        ztats.ShouldBeTrue();
        after.ShouldBeFalse();
    }
}
