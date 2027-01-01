using static WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests.PlayerSidecarFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class ParseTests
{
    [Fact]
    public void Parse_GivenASidecarWithEverySectionSaved_ShouldKeepEverySection()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("AVATAR");
        sidecar.MarkPeriodKnown(0).ShouldBeTrue();
        sidecar.MarkPeriodKnown(3).ShouldBeTrue();
        sidecar.MarkWorldCellSeen(2, 63, 63).ShouldBeTrue();
        sidecar.MarkWorldCellSeen(2, 0, 0).ShouldBeTrue();
        sidecar.MarkMapCellSeen(7, 15, 15, 15).ShouldBeTrue();
        sidecar.MarkMapCellSeen(7, 0, 1, 2).ShouldBeTrue();
        sidecar.MarkDoorKnown(7, 3, 4, 5).ShouldBeTrue();
        sidecar.MarkEastWallSeen(7, 2, 9).ShouldBeTrue();
        sidecar.AddConversation("GUARD", "HALT!").ShouldBeTrue();
        sidecar.AddConversation("JESTER", "HA \"HA\" \u00e9").ShouldBeTrue();

        // Act.
        var loaded = RoundTrip(sidecar);

        // Assert.
        loaded.IsPeriodKnown(0).ShouldBeTrue();
        loaded.IsPeriodKnown(1).ShouldBeFalse();
        loaded.IsPeriodKnown(3).ShouldBeTrue();
        loaded.IsWorldCellSeen(2, 63, 63).ShouldBeTrue();
        loaded.IsWorldCellSeen(2, 0, 0).ShouldBeTrue();
        loaded.IsWorldCellSeen(2, 1, 0).ShouldBeFalse();
        loaded.IsWorldCellSeen(1, 0, 0).ShouldBeFalse();
        loaded.IsMapCellSeen(7, 15, 15, 15).ShouldBeTrue();
        loaded.IsMapCellSeen(7, 0, 1, 2).ShouldBeTrue();
        loaded.IsMapCellSeen(7, 0, 2, 1).ShouldBeFalse();
        loaded.IsMapCellSeen(8, 0, 1, 2).ShouldBeFalse();
        loaded.IsDoorKnown(7, 3, 4, 5).ShouldBeTrue();
        loaded.IsDoorKnown(7, 3, 5, 4).ShouldBeFalse();
        loaded.IsDoorKnown(7, 0, 4, 5).ShouldBeFalse();
        loaded.IsEastWallSeen(7, 2, 9).ShouldBeTrue();
        loaded.IsEastWallSeen(7, 2, 8).ShouldBeFalse();
        loaded.IsEastWallSeen(7, 3, 9).ShouldBeFalse();
        loaded.IsMapCellSeen(7, 2, 15, 9).ShouldBeFalse();
        loaded.Conversations.ShouldBe([new Conversation("GUARD", "HALT!"), new Conversation("JESTER", "HA \"HA\" \u00e9")]);
    }

    [Fact]
    public void Parse_GivenADifferentName_ShouldReportAMismatch()
    {
        // Arrange.
        byte[] bytes = PlayerSidecar.Create("AVATAR").ToUtf8();

        // Act.
        var status = PlayerSidecar.Parse(bytes, "BRITISH", out var sidecar);

        // Assert.
        status.ShouldBe(SidecarStatus.IdentityMismatch);
        sidecar.ShouldBeNull();
    }

    [Fact]
    public void Parse_GivenUnknownSections_ShouldKeepThemOnSave()
    {
        // Arrange.
        const string json = """{"schemaVersion":1,"identity":{"name":"AVATAR"},"future":{"a":[1,2]},"note":"hi","gone":null}""";
        PlayerSidecar.Parse(Encoding.UTF8.GetBytes(json), "AVATAR", out var sidecar).ShouldBe(SidecarStatus.Usable);
        sidecar!.MarkPeriodKnown(1);

        // Act.
        string written = Encoding.UTF8.GetString(sidecar.ToUtf8());

        // Assert.
        written.ShouldContain("\"future\"");
        written.ShouldContain("\"note\": \"hi\"");
        written.ShouldContain("\"gone\": null");
        written.ShouldContain("knownPeriods");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"schemaVersion":2,"identity":{"name":"AVATAR"}}""")]
    [InlineData("""{"schemaVersion":0,"identity":{"name":"AVATAR"}}""")]
    [InlineData("""{"schemaVersion":"1","identity":{"name":"AVATAR"}}""")]
    [InlineData("""{"schemaVersion":1}""")]
    [InlineData("""{"schemaVersion":1,"identity":{}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":5}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"knownPeriods":true}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"knownPeriods":[true]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"knownPeriods":[true,true,true,true,1]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"worldCells":[]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"worldCells":{"5":"00"}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"worldCells":{"x":"00"}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"worldCells":{"0":"00"}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"mapCells":{}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"mapCells":[1]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"mapCells":[{"map":1,"level":16,"cells":"00"}]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"mapCells":[{"map":1,"level":1,"cells":"zz"}]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"doorCells":{}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"doorCells":[1]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"doorCells":[{"map":1,"level":16,"cells":"00"}]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"doorCells":[{"map":1,"level":1,"cells":"zz"}]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"eastWalls":{}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"eastWalls":[{"map":1,"level":16,"cells":"00"}]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"conversations":{}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"conversations":[1]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"conversations":[{"person":"A"}]}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"conversations":[{"person":null,"text":"x"}]}""")]
    public void Parse_GivenABadShape_ShouldBeUnreadable(string json) => Parse(json).ShouldBe(SidecarStatus.Unreadable);

    [Theory]
    [InlineData("mapCells")]
    [InlineData("doorCells")]
    public void Parse_GivenARepeatedMapLevel_ShouldBeUnreadable(string section)
    {
        // Arrange.
        string cells = new('0', 64);
        string json = $$"""{"schemaVersion":1,"identity":{"name":"AVATAR"},"{{section}}":[{"map":1,"level":1,"cells":"{{cells}}"},{"map":1,"level":1,"cells":"{{cells}}"}]}""";

        // Act and assert.
        Parse(json).ShouldBe(SidecarStatus.Unreadable);
    }

    [Fact]
    public void Parse_GivenATooLargeFile_ShouldBeUnreadable()
    {
        // Act.
        var status = PlayerSidecar.Parse(new byte[PlayerSidecar.MaximumBytes + 1], "A", out var sidecar);

        // Assert.
        status.ShouldBe(SidecarStatus.Unreadable);
        sidecar.ShouldBeNull();
    }

    [Fact]
    public void Parse_GivenAllZeroCellSections_ShouldDropThemOnWrite()
    {
        // Arrange.
        string world = new('0', 1024), cells = new('0', 64);
        string json = $$"""{"schemaVersion":1,"identity":{"name":"AVATAR"},"knownPeriods":[false,false,false,false,false],"worldCells":{"1":"{{world}}"},"mapCells":[{"map":1,"level":1,"cells":"{{cells}}"}]}""";
        PlayerSidecar.Parse(Encoding.UTF8.GetBytes(json), "AVATAR", out var sidecar).ShouldBe(SidecarStatus.Usable);

        // Act.
        string written = Encoding.UTF8.GetString(sidecar!.ToUtf8());

        // Assert.
        written.ShouldNotContain("worldCells");
        written.ShouldNotContain("mapCells");
        written.ShouldNotContain("knownPeriods");
    }

    [Fact]
    public void Parse_GivenADuplicateConversationInTheFile_ShouldHoldItOnce()
    {
        // Arrange.
        const string json = """{"schemaVersion":1,"identity":{"name":"AVATAR"},"conversations":[{"person":"A","text":"x"},{"person":"A","text":"x"}]}""";
        PlayerSidecar.Parse(Encoding.UTF8.GetBytes(json), "AVATAR", out var sidecar).ShouldBe(SidecarStatus.Usable);

        // Assert.
        sidecar!.Conversations.Count.ShouldBe(1);
    }
}
