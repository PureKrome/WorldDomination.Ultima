using System.Text;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class PlayerSidecarTests
{
    private static PlayerSidecar RoundTrip(PlayerSidecar source, string name = "AVATAR")
    {
        var status = PlayerSidecar.Parse(source.ToUtf8(), name, out var parsed);
        status.ShouldBe(SidecarStatus.Usable);
        return parsed!;
    }

    private static SidecarStatus Parse(string json, string name = "AVATAR") => PlayerSidecar.Parse(Encoding.UTF8.GetBytes(json), name, out _);

    [Fact]
    public void Create_IsEmpty_AndWritesOnlyTheSchemaAndIdentity()
    {
        // Act.
        string json = Encoding.UTF8.GetString(PlayerSidecar.Create("AVATAR").ToUtf8());

        // Assert.
        json.ShouldContain("\"schemaVersion\": 1");
        json.ShouldContain("\"name\": \"AVATAR\"");
        json.ShouldNotContain("knownPeriods");
        json.ShouldNotContain("worldCells");
        json.ShouldNotContain("mapCells");
        json.ShouldNotContain("conversations");
    }

    [Fact]
    public void RoundTrip_KeepsEverySection()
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
    public void Marks_ReportChange_AndRefuseOutOfRange()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");

        // Act and assert.
        sidecar.MarkPeriodKnown(5).ShouldBeFalse();
        sidecar.MarkPeriodKnown(-1).ShouldBeFalse();
        sidecar.MarkPeriodKnown(4).ShouldBeTrue();
        sidecar.MarkPeriodKnown(4).ShouldBeFalse();
        sidecar.IsPeriodKnown(9).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(0, 64, 0).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(0, 0, -1).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(5, 0, 0).ShouldBeFalse();
        sidecar.MarkWorldCellSeen(0, 5, 5).ShouldBeTrue();
        sidecar.MarkWorldCellSeen(0, 5, 5).ShouldBeFalse();
        sidecar.IsWorldCellSeen(0, 64, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(256, 0, 0, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 16, 0, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 0, 16, 0).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 0, 0, -1).ShouldBeFalse();
        sidecar.MarkMapCellSeen(0, 0, 3, 3).ShouldBeTrue();
        sidecar.MarkMapCellSeen(0, 0, 3, 3).ShouldBeFalse();
        sidecar.IsMapCellSeen(0, 99, 3, 3).ShouldBeFalse();
    }

    [Fact]
    public void AddConversation_IsUniqueByPersonAndText()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");

        // Act and assert.
        sidecar.AddConversation("GUARD", "HALT").ShouldBeTrue();
        sidecar.AddConversation("GUARD", "HALT").ShouldBeFalse();
        sidecar.AddConversation("CLERIC", "HALT").ShouldBeTrue();
        sidecar.AddConversation("GUARD", "HALT.").ShouldBeTrue();
        sidecar.AddConversation("GUARD", string.Empty).ShouldBeFalse();
        sidecar.AddConversation("GUARD", new string('x', 4097)).ShouldBeFalse();
        sidecar.Conversations.Count.ShouldBe(3);
    }

    [Fact]
    public void Parse_OtherName_IsAMismatch()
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
    public void Parse_UnknownSections_AreKeptOnSave()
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
    public void Parse_BadShape_IsUnreadable(string json) => Parse(json).ShouldBe(SidecarStatus.Unreadable);

    [Theory]
    [InlineData("mapCells")]
    [InlineData("doorCells")]
    public void Parse_RepeatedMapLevel_IsUnreadable(string section)
    {
        // Arrange.
        string cells = new('0', 64);
        string json = $$"""{"schemaVersion":1,"identity":{"name":"AVATAR"},"{{section}}":[{"map":1,"level":1,"cells":"{{cells}}"},{"map":1,"level":1,"cells":"{{cells}}"}]}""";

        // Act and assert.
        Parse(json).ShouldBe(SidecarStatus.Unreadable);
    }

    [Fact]
    public void Parse_TooLarge_IsUnreadable()
    {
        // Act.
        var status = PlayerSidecar.Parse(new byte[PlayerSidecar.MaximumBytes + 1], "A", out var sidecar);

        // Assert.
        status.ShouldBe(SidecarStatus.Unreadable);
        sidecar.ShouldBeNull();
    }

    [Fact]
    public void Parse_AllZeroCellSections_AreDroppedOnWrite()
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
    public void Parse_DuplicateConversationInFile_IsHeldOnce()
    {
        // Arrange.
        const string json = """{"schemaVersion":1,"identity":{"name":"AVATAR"},"conversations":[{"person":"A","text":"x"},{"person":"A","text":"x"}]}""";
        PlayerSidecar.Parse(Encoding.UTF8.GetBytes(json), "AVATAR", out var sidecar).ShouldBe(SidecarStatus.Usable);

        // Assert.
        sidecar!.Conversations.Count.ShouldBe(1);
    }

    [Fact]
    public void Create_NullName_Throws() => Should.Throw<ArgumentNullException>(() => PlayerSidecar.Create(null!));

    [Fact]
    public void MergeMap_UnitesEverythingRemembered_AndLeavesTheSourceAlone()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");
        sidecar.MarkMapCellSeen(10, 2, 1, 1);
        sidecar.MarkMapCellSeen(12, 2, 3, 3);
        sidecar.MarkDoorKnown(12, 5, 4, 4);
        sidecar.MarkEastWallSeen(12, 6, 7);

        // Act.
        bool first = sidecar.MergeMap(12, 10);
        bool again = sidecar.MergeMap(12, 10);

        // Assert.
        first.ShouldBeTrue();
        again.ShouldBeFalse();
        sidecar.IsMapCellSeen(10, 2, 1, 1).ShouldBeTrue();
        sidecar.IsMapCellSeen(10, 2, 3, 3).ShouldBeTrue();
        sidecar.IsDoorKnown(10, 5, 4, 4).ShouldBeTrue();
        sidecar.IsEastWallSeen(10, 6, 7).ShouldBeTrue();
        sidecar.IsMapCellSeen(12, 2, 3, 3).ShouldBeTrue();
        sidecar.IsMapCellSeen(12, 2, 1, 1).ShouldBeFalse();
    }

    [Fact]
    public void MergeMap_SameMapOrOutOfRange_ChangesNothing()
    {
        var sidecar = PlayerSidecar.Create("A");
        sidecar.MarkMapCellSeen(10, 0, 0, 0);
        sidecar.MergeMap(10, 10).ShouldBeFalse();
        sidecar.MergeMap(10, -1).ShouldBeFalse();
        sidecar.MergeMap(256, 10).ShouldBeFalse();
    }
}
