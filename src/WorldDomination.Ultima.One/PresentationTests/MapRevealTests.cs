using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The map's reveals option: how secret doors are shown, the monster marks, and the option itself.</summary>
public sealed class MapRevealTests
{
    [Theory]
    [InlineData(DungeonMapFeature.SecretDoor, false, DungeonMapFeature.Wall)]
    [InlineData(DungeonMapFeature.SecretDoor, true, DungeonMapFeature.SecretDoor)]
    [InlineData(DungeonMapFeature.FoundSecretDoor, false, DungeonMapFeature.FoundSecretDoor)]
    [InlineData(DungeonMapFeature.FoundSecretDoor, true, DungeonMapFeature.FoundSecretDoor)]
    [InlineData(DungeonMapFeature.Wall, true, DungeonMapFeature.Wall)]
    [InlineData(DungeonMapFeature.Door, false, DungeonMapFeature.Door)]
    public void ShownFeature_HidesOnlyUnfoundSecretDoorsUnlessRevealed(DungeonMapFeature feature, bool reveal, DungeonMapFeature shown)
    {
        // Act.
        var result = FrameComposer.ShownFeature(feature, reveal);

        // Assert.
        result.ShouldBe(shown);
    }

    [Fact]
    public void MonsterMarks_EveryTypeOfTheNameTable_HasItsOwnLetter()
    {
        // Act.
        var letters = Enumerable.Range(0, 25).Select(type => MonsterMarks.For(type).Letter).ToList();

        // Assert.
        letters.Distinct().Count().ShouldBe(25);
        letters.ShouldNotContain('?');
        MonsterMarks.For(99).Letter.ShouldBe('?');
    }

    [Fact]
    public void PackLegend_Entries_FillRowsTwoSpacesApartAndWrap()
    {
        // Arrange.
        (char, int, string)[] entries = [('S', 0xaaaaaa, "secret door"), ('K', 0xffffff, "Skeleton"), ('c', 0x55ff55, "Carrion creeper")];

        // Act.
        var rows = FrameComposer.PackLegend(entries, 28);

        // Assert. "S secret door  K Skeleton" is 25 columns; the creeper (17) starts a new row.
        rows.Count.ShouldBe(2);
        rows[0].ShouldBe([(0, "S", 0xaaaaaa), (2, "secret door", 0xffffff), (15, "K", 0xffffff), (17, "Skeleton", 0xffffff)]);
        rows[1].ShouldBe([(0, "c", 0x55ff55), (2, "Carrion creeper", 0xffffff)]);
    }

    [Fact]
    public void Legend_NoLettersOnTheMap_IsEmpty()
    {
        // Arrange.
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        _ = session.EnterDungeon();
        var shown = OverlayNotebook.Map(session).ShouldNotBeNull();

        // Act.
        var legend = FrameComposer.MapLegend(shown, null);

        // Assert. Without reveals and with no secret door found, the map draws no letters.
        legend.ShouldBeEmpty();
    }

    [Fact]
    public void Option_OffByDefault_AndOnWhenSet()
    {
        // Arrange.
        const string descriptor = """
            {
              "schemaVersion": 1,
              "game": "ultima1",
              "options": [ { "id": "mapReveals", "label": "Map reveals", "kind": "bool", "scope": "live", "default": false } ]
            }
            """;
        using var off = new OverlayHarness(descriptor);
        using var on = new OverlayHarness(descriptor, """{ "mapReveals": true }""");

        // Act.
        var panel = new SidePanel(on.Overlay);

        // Assert.
        off.Overlay.MapRevealsEnabled.ShouldBeFalse();
        on.Overlay.MapRevealsEnabled.ShouldBeTrue();
        panel.Reveals.ShouldBeTrue();
    }
}
