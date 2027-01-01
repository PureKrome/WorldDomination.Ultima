namespace WorldDomination.Ultima.One.DomainTests.Saves.SlotSidecarTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class ParseTests
{
    [Fact]
    public void Parse_GivenMapEntriesThisBuildCannotRead_ShouldKeepThemOnRewrite()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        string json = """
            {
              "schemaVersion": 1,
              "identity": { "name": "QA Walker", "seed": 7 },
              "dungeonMaps": [ { "x": 1, "y": 2, "level": 99, "rows": [] }, "text" ]
            }
            """;

        // Act.
        var status = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), identity, out var sidecar);
        var written = JsonNode.Parse(sidecar!.ToUtf8())!["dungeonMaps"]!.AsArray();

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        sidecar.DungeonMaps.ShouldBeEmpty();
        written.Count.ShouldBe(2);
    }

    [Fact]
    public void Parse_GivenAMapSectionThatIsNotAList_ShouldBeUnreadable()
    {
        // Arrange.
        string json = """{ "schemaVersion": 1, "identity": { "name": "QA Walker", "seed": 7 }, "dungeonMaps": 5 }""";

        // Act.
        var status = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), new SlotIdentity("QA Walker", 7), out var sidecar);

        // Assert.
        status.ShouldBe(SidecarStatus.Unreadable);
        sidecar.ShouldBeNull();
    }

    [Theory]
    [InlineData("""{ "x": 1, "y": 2, "level": 1, "rows": [ "?", "?", "?", "?", "?", "?", "?", "?", "?", "?", "?" ] }""")]
    [InlineData("""{ "x": 1, "y": 2, "level": 1, "rows": [ "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "??????????Z" ] }""")]
    [InlineData("""{ "x": 1, "y": 2, "level": 1 }""")]
    [InlineData("""{ "x": "one", "y": 2, "level": 1, "rows": [] }""")]
    [InlineData("""{ "x": 1, "y": 2, "level": 1, "rows": [ 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 ] }""")]
    public void Parse_GivenAMalformedMap_ShouldSkipItAndNotInventOne(string entry)
    {
        // Arrange.
        string json = $$"""{ "schemaVersion": 1, "identity": { "name": "QA Walker", "seed": 7 }, "dungeonMaps": [ {{entry}} ] }""";

        // Act.
        var status = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), new SlotIdentity("QA Walker", 7), out var sidecar);

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        sidecar!.DungeonMaps.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_GivenTheSameLevelTwice_ShouldKeepTheFirstAndTheDuplicateAsIs()
    {
        // Arrange.
        string rows = string.Join(", ", Enumerable.Repeat("\"???????????\"", 11));
        string entry = $$"""{ "x": 1, "y": 2, "level": 4, "rows": [ {{rows}} ] }""";
        string json = $$"""{ "schemaVersion": 1, "identity": { "name": "QA Walker", "seed": 7 }, "dungeonMaps": [ {{entry}}, {{entry}} ] }""";

        // Act.
        _ = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), new SlotIdentity("QA Walker", 7), out var sidecar);

        // Assert.
        sidecar!.DungeonMaps.Count.ShouldBe(1);
        JsonNode.Parse(sidecar.ToUtf8())!["dungeonMaps"]!.AsArray().Count.ShouldBe(2);
    }
}
