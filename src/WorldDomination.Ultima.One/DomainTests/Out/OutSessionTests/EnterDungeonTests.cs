namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class EnterDungeonTests : OutSessionTestsBase
{
    [Fact]
    public void EnterDungeon_GivenAnySetting_ShouldRecordTheDrawnView()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();

        // Act.
        var map = session.DungeonMaps.ShouldHaveSingleItem();

        // Assert.
        (map.EntranceX, map.EntranceY, map.Level).ShouldBe((48, 11, 1));
        map.At(1, 1).ShouldBe(DungeonMapFeature.LadderUp);
        map.SeenCount.ShouldBeGreaterThan(5);
        map.At(9, 9).ShouldBe(DungeonMapFeature.Unseen);
    }
}
