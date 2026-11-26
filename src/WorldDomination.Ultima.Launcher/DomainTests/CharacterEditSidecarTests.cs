using System.Buffers.Binary;
using System.Text;
using System.Text.Json.Nodes;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests;

/// <summary>
/// The launcher edits a slot with the sidecar kept (U1-15, #165): the identity (name and seed word) still matches after the edit, unknown sections and
/// quest history survive, and a sidecar of another character is never altered.
/// </summary>
public sealed class CharacterEditSidecarTests
{
    private const string Own = """
        {
          "schemaVersion": 1,
          "identity": { "name": "Avatar", "seed": 4660 },
          "questHistory": [
            { "castle": 1, "reward": "strength", "value": 4, "turns": 10 },
            { "castle": 2, "reward": "gem", "value": 3, "turns": 11 },
            { "castle": 9, "reward": "wand", "value": 1, "turns": 12 },
            "not an entry"
          ],
          "futureFeature": { "kept": [1, 2, 3] },
          "nothing": null
        }
        """;

    private static byte[] Record(string name = "Avatar")
    {
        var bytes = new byte[PlayerRecord.Size];
        Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x28), 200);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0x32), 0x1234);
        return bytes;
    }

    private static (CharacterEditMenu Menu, PlayerSlotStorage Storage, string Path) Slot(TempDirectory temp, string? sidecar)
    {
        string saves = Directory.CreateDirectory(temp.Combine("saves")).FullName;
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        var storage = new PlayerSlotStorage(saves, install);
        string path = System.IO.Path.Combine(saves, "PLAYER1.U1");
        File.WriteAllBytes(path, Record());
        if (sidecar is not null)
        {
            File.WriteAllText(path + ".json", sidecar);
        }

        return (new CharacterEditMenu(storage), storage, path);
    }

    private static CharacterEditResult EditFood(CharacterEditMenu menu)
    {
        var loaded = menu.Load(1, out _)!;
        return menu.Save(1, loaded, new Dictionary<string, int> { ["food"] = 321 });
    }

    [Fact]
    public void Edit_KeepsTheQuestHistoryTheUnknownSectionsAndTheIdentity()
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
    public void Edit_ASidecarThatIsNotThisCharacters_IsOverwrittenCleanAndTheRecordIsSaved(string kind)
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
    public void ReadSidecar_AForeignFile_IsNeverChangedByReading()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string foreign = Own.Replace("Avatar", "Someone", StringComparison.Ordinal);
        var (_, storage, path) = Slot(temp, foreign);

        // Act.
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(File.ReadAllBytes(path)));

        // Assert.
        sidecar.QuestHistory.ShouldBeEmpty();
        File.ReadAllText(path + ".json").ShouldBe(foreign);
        File.Exists(path + ".json.bak").ShouldBeFalse();
    }

    [Fact]
    public void Sidecar_AddedQuestHistory_RoundTripsThroughItsFile()
    {
        // Arrange.
        var identity = new SlotIdentity("Avatar", 0x1234);
        var sidecar = SlotSidecar.Create(identity);
        sidecar.AddQuestHistory(new QuestHistoryEntry(3, QuestReward.Strength, 7, 100));
        sidecar.AddQuestHistory(new QuestHistoryEntry(4, QuestReward.Gem, 1, 200));

        // Act.
        var status = SlotSidecar.Parse(sidecar.ToUtf8(), identity, out var parsed);

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        parsed!.QuestHistory.ShouldBe([new QuestHistoryEntry(3, QuestReward.Strength, 7, 100), new QuestHistoryEntry(4, QuestReward.Gem, 1, 200)]);
        SlotSidecar.Parse(sidecar.ToUtf8(), new SlotIdentity("Avatar", 1), out _).ShouldBe(SidecarStatus.IdentityMismatch);
    }

    [Fact]
    public void Edit_AFileThatCannotBeReplaced_ReportsFailedAndKeepsTheSlot()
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

    private static string MapJson(string rowSeven) => $$"""
        {
          "schemaVersion": 1,
          "identity": { "name": "Avatar", "seed": 4660 },
          "dungeonMaps": [
            { "x": 48, "y": 11, "level": 1, "rows": [ "???????????", "?.#D^v.....", "???????????", "???????????", "???????????", "???????????", "???????????", "{{rowSeven}}", "???????????", "???????????", "???????????" ] },
            { "x": 48, "y": 11, "level": 1, "rows": [ "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????" ] },
            "not a map"
          ]
        }
        """;

    [Fact]
    public void Edit_KeepsTheDungeonMapsAndAnyEntryItDoesNotUnderstand()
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

    [Fact]
    public void RecordDungeonCells_NewAndRevisitedLevels_ArePersistedWithTheSidecar()
    {
        // Arrange.
        var identity = new SlotIdentity("Avatar", 0x1234);
        var sidecar = SlotSidecar.Create(identity);

        // Act.
        bool first = sidecar.RecordDungeonCells(1, 2, 1, [(0, 0, DungeonMapFeature.Open), (1, 0, DungeonMapFeature.Wall)]);
        bool second = sidecar.RecordDungeonCells(3, 4, 2, [(5, 5, DungeonMapFeature.Door)]);
        bool again = sidecar.RecordDungeonCells(1, 2, 1, [(0, 0, DungeonMapFeature.Open)]);
        var status = SlotSidecar.Parse(sidecar.ToUtf8(), identity, out var parsed);

        // Assert.
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        again.ShouldBeTrue(); // Moved to the end as the most recent.
        status.ShouldBe(SidecarStatus.Usable);
        parsed!.DungeonMaps.Select(map => map.Level).ToList().ShouldBe([2, 1]);
        parsed.DungeonMaps[1].At(1, 0).ShouldBe(DungeonMapFeature.Wall);
    }
}
