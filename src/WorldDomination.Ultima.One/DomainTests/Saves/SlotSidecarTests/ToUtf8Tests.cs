using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutSessionTestsBase;

namespace WorldDomination.Ultima.One.DomainTests.Saves.SlotSidecarTests;

/// <summary>
/// <para>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</para>
/// <para>
/// Force fields on the dungeon map and the keep level changes option (#187): what the map shows when a level is generated again, and what a
/// level keeps between ladders while the option is on.
/// </para>
/// </summary>
public sealed class ToUtf8Tests
{
    [Fact]
    public void ToUtf8_GivenSecretDoors_ShouldRoundTripAsLowerAndUpperS()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        var sidecar = SlotSidecar.Create(identity);
        _ = sidecar.RecordDungeonCells(48, 11, 2, [(2, 1, DungeonMapFeature.SecretDoor), (3, 1, DungeonMapFeature.SecretDoor), (3, 1, DungeonMapFeature.Door)]);

        // Act.
        byte[] bytes = sidecar.ToUtf8();
        _ = SlotSidecar.Parse(bytes, identity, out var reloaded);

        // Assert.
        string text = System.Text.Encoding.UTF8.GetString(bytes);
        text.ShouldContain("??sS");
        var map = reloaded!.DungeonMaps.ShouldHaveSingleItem();
        map.At(2, 1).ShouldBe(DungeonMapFeature.SecretDoor);
        map.At(3, 1).ShouldBe(DungeonMapFeature.FoundSecretDoor);
    }

    [Fact]
    public void ToUtf8_GivenMapsAndOtherSections_ShouldRoundTripTheMapsAndKeepTheOtherSections()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        var sidecar = SlotSidecar.Create(identity);
        var run = OpenRun();
        run.Grid[2, 1] = DungeonCell.Door;
        run.Grid[1, 1] = DungeonCell.LadderUp;
        _ = sidecar.RecordDungeonCells(48, 11, 3, DungeonSight.Seen(run));
        sidecar.AddQuestHistory(new(1, QuestReward.Strength, 3, 5));

        // Act.
        byte[] bytes = sidecar.ToUtf8();
        var status = SlotSidecar.Parse(bytes, identity, out var reloaded);

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        var map = reloaded!.DungeonMaps.ShouldHaveSingleItem();
        (map.EntranceX, map.EntranceY, map.Level).ShouldBe((48, 11, 3));
        map.At(1, 1).ShouldBe(DungeonMapFeature.LadderUp);
        map.At(2, 1).ShouldBe(DungeonMapFeature.Door);
        map.At(5, 5).ShouldBe(DungeonMapFeature.Unseen);
        map.SeenCount.ShouldBe(sidecar.DungeonMaps[0].SeenCount);
        reloaded.QuestHistory.Count.ShouldBe(1);
        reloaded.ToUtf8().ShouldBe(bytes);
    }

    [Fact]
    public void ToUtf8_GivenForceFields_ShouldRoundTripAsLowerF()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        var sidecar = SlotSidecar.Create(identity);
        _ = sidecar.RecordDungeonCells(48, 11, 2, [(2, 1, DungeonMapFeature.ForceField)]);

        // Act.
        byte[] bytes = sidecar.ToUtf8();
        _ = SlotSidecar.Parse(bytes, identity, out var reloaded);

        // Assert.
        System.Text.Encoding.UTF8.GetString(bytes).ShouldContain("??f");
        reloaded!.DungeonMaps.ShouldHaveSingleItem().At(2, 1).ShouldBe(DungeonMapFeature.ForceField);
    }
}
