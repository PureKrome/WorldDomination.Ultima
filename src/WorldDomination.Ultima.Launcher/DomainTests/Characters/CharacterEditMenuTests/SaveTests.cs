using System.Buffers.Binary;
using System.Text.Json.Nodes;
using WorldDomination.Ultima.One.Domain.Saves;
using static WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests.CharacterEditMenuFixture;
using static WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests.CharacterEditSidecarFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests;

/// <summary>
/// <para>The launcher's "Edit character" action (U1-18, #165): list the slots, read a character, write only what changed.</para>
/// <para>
/// The launcher edits a slot with the sidecar kept (U1-15, #165): the identity (name and seed word) still matches after the edit, unknown sections and
/// quest history survive, and a sidecar of another character is never altered.
/// </para>
/// </summary>
public sealed class SaveTests
{
    [Fact]
    public void Save_GivenChangedFields_ShouldWriteOnlyThoseFieldsThroughTheStagedWrite()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        byte[] original = CharacterEditMenuFixture.Record();
        File.WriteAllBytes(path, original);
        var loaded = menu.Load(1, out _)!;
        var chosen = new Dictionary<string, int>(loaded.Values) { ["coins"] = 5000, ["food"] = loaded.Values["food"], ["class"] = 2 };

        // Act.
        var result = menu.Save(1, loaded, chosen);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        byte[] expected = original.ToArray();
        Word(expected, 0x24, 5000);
        Word(expected, 0x12, 2);
        File.ReadAllBytes(path).ShouldBe(expected);
        File.ReadAllBytes(path + ".bak").ShouldBe(original);
        File.Exists(path + ".json").ShouldBeTrue();
    }

    [Fact]
    public void Save_GivenNothingChanged_ShouldApplyWithoutWritingAnything()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        File.WriteAllBytes(path, CharacterEditMenuFixture.Record());
        var loaded = menu.Load(1, out _)!;

        // Act.
        var result = menu.Save(1, loaded, loaded.Values);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        File.Exists(path + ".bak").ShouldBeFalse();
        File.Exists(path + ".json").ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenAValueOutsideTheBound_ShouldRejectItWithTheSentenceAndKeepTheSlot()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        byte[] original = CharacterEditMenuFixture.Record();
        File.WriteAllBytes(path, original);
        var loaded = menu.Load(1, out _)!;

        // Act.
        var result = menu.Save(1, loaded, new Dictionary<string, int> { ["strength"] = 100 });

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Rejected>().Errors[0].ShouldBe("Strength must be from 5 to 99.");
        File.ReadAllBytes(path).ShouldBe(original);
    }

    [Fact]
    public void Save_GivenASlotReplacedAfterItWasLoaded_ShouldRefuseTheSave()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        File.WriteAllBytes(path, CharacterEditMenuFixture.Record());
        var loaded = menu.Load(1, out _)!;
        byte[] other = CharacterEditMenuFixture.Record("Someone");
        File.WriteAllBytes(path, other);

        // Act.
        var result = menu.Save(1, loaded, new Dictionary<string, int> { ["coins"] = 1 });

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Failed>().Reason.ShouldContain("different character");
        File.ReadAllBytes(path).ShouldBe(other);
    }

    [Fact]
    public void Save_GivenAQuestHistoryAndUnknownSections_ShouldKeepThemAndTheIdentity()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, storage, path) = Slot(temp, Own);

        // Act.
        var result = EditFood(menu);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        var written = new PlayerRecord(File.ReadAllBytes(path));
        var sidecar = storage.ReadSidecar(1, written);
        sidecar.Identity.ShouldBe(new SlotIdentity("Avatar", 0x1234));
        sidecar.QuestHistory.ShouldBe([new QuestHistoryEntry(1, QuestReward.Strength, 4, 10), new QuestHistoryEntry(2, QuestReward.Gem, 3, 11)]);
        var json = JsonNode.Parse(File.ReadAllText(path + ".json"))!;
        json["futureFeature"]!["kept"]!.AsArray().Count.ShouldBe(3);
        json.AsObject().ContainsKey("nothing").ShouldBeTrue();
        File.ReadAllText(path + ".json.bak").ShouldBe(Own);
    }

    [Theory]
    [InlineData("other")]
    [InlineData("garbage")]
    [InlineData("newer")]
    [InlineData("history")]
    [InlineData("seed")]
    public void Save_GivenASidecarThatIsNotThisCharacters_ShouldOverwriteItCleanAndSaveTheRecord(string kind)
    {
        // Arrange.
        string foreign = kind switch
        {
            "other" => Own.Replace("Avatar", "Someone", StringComparison.Ordinal),
            "garbage" => "{ not json",
            "newer" => Own.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2", StringComparison.Ordinal),
            "history" => Own.Replace("\"questHistory\": [", "\"questHistory\": {\"x\": [", StringComparison.Ordinal).Replace("],\n  \"futureFeature\"", "]},\n  \"futureFeature\"", StringComparison.Ordinal),
            _ => Own.Replace("4660", "70000", StringComparison.Ordinal)
        };
        using var temp = new TempDirectory();
        var (menu, storage, path) = Slot(temp, foreign);

        // Act.
        var result = EditFood(menu);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        BinaryPrimitives.ReadInt16LittleEndian(File.ReadAllBytes(path).AsSpan(0x28)).ShouldBe((short)321);
        var record = new PlayerRecord(File.ReadAllBytes(path));
        SlotSidecar.Parse(File.ReadAllBytes(path + ".json"), SlotIdentity.From(record), out var written)
            .ShouldBe(SidecarStatus.Usable);
        written!.QuestHistory.ShouldBeEmpty();
        File.ReadAllText(path + ".json.bak").ShouldBe(foreign);
        storage.ReadSidecar(1, record).QuestHistory.ShouldBeEmpty();
    }

    [Fact]
    public void Save_GivenAFileThatCannotBeReplaced_ShouldReportFailedAndKeepTheSlot()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, _, path) = Slot(temp, Own);
        var loaded = menu.Load(1, out _)!;
        byte[] before = File.ReadAllBytes(path);
        using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);

        // Act.
        var result = menu.Save(1, loaded, new Dictionary<string, int> { ["food"] = 321 });

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Failed>();
        locked.Dispose();
        File.ReadAllBytes(path).ShouldBe(before);
    }

    [Fact]
    public void Save_GivenDungeonMapsAndAnEntryItDoesNotUnderstand_ShouldKeepThem()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, storage, path) = Slot(temp, MapJson("???.??????#"));

        // Act.
        var result = EditFood(menu);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(File.ReadAllBytes(path)));
        sidecar.DungeonMaps.Count.ShouldBe(1);
        var map = sidecar.DungeonMaps[0];
        (map.EntranceX, map.EntranceY, map.Level).ShouldBe((48, 11, 1));
        map.At(1, 1).ShouldBe(DungeonMapFeature.Open);
        map.At(2, 1).ShouldBe(DungeonMapFeature.Wall);
        map.At(3, 1).ShouldBe(DungeonMapFeature.Door);
        map.At(4, 1).ShouldBe(DungeonMapFeature.LadderUp);
        map.At(5, 1).ShouldBe(DungeonMapFeature.LadderDown);
        map.At(0, 0).ShouldBe(DungeonMapFeature.Unseen);
        map.At(99, 0).ShouldBe(DungeonMapFeature.Unseen);
        map.SeenCount.ShouldBeGreaterThan(5);
        File.ReadAllText(path + ".json").ShouldContain("not a map");
    }
}
