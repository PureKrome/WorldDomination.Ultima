using System.Buffers.Binary;
using System.Text;
using System.Text.Json.Nodes;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SlotSidecarTests : IDisposable
{
    private const string Name = "QA Walker";
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-sidecar-");

    [Fact]
    public void ReadSidecar_NoFile_LoadsEmpty()
    {
        // Arrange.
        var storage = CreateStorage();
        var record = new PlayerRecord(PlayerRecordFixture.Create());

        // Act.
        var sidecar = storage.ReadSidecar(1, record);

        // Assert.
        sidecar.Identity.ShouldBe(new SlotIdentity(Name, PlayerRecordFixture.Seed));
        sidecar.QuestHistory.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("seed")]
    [InlineData("name")]
    [InlineData("garbage")]
    [InlineData("newerSchema")]
    [InlineData("badHistory")]
    public void ReadSidecar_ForeignOrUnreadableFile_IsIgnoredAndKept(string problem)
    {
        // Arrange.
        var storage = CreateStorage();
        var record = new PlayerRecord(PlayerRecordFixture.Create());
        string path = SidecarPath(storage, 1);
        string json = problem switch
        {
            "seed" => Json(Name, PlayerRecordFixture.Seed + 1, history: Entry(1)),
            "name" => Json("Someone Else", PlayerRecordFixture.Seed, history: Entry(1)),
            "garbage" => "{ not json",
            "newerSchema" => Json(Name, PlayerRecordFixture.Seed, schema: 2, history: Entry(1)),
            _ => Json(Name, PlayerRecordFixture.Seed, history: "\"oops\"")
        };
        File.WriteAllText(path, json);

        // Act.
        var sidecar = storage.ReadSidecar(1, record);
        string after = File.ReadAllText(path);

        // Assert.
        sidecar.QuestHistory.ShouldBeEmpty();
        after.ShouldBe(json);
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("garbage")]
    [InlineData("newerSchema")]
    [InlineData("unknownSchema")]
    [InlineData("badHistory")]
    public void UpdateSlot_UnusableSidecar_IsOverwrittenWithACleanCurrentFile(string problem)
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string old = problem switch
        {
            "foreign" => Json("Someone Else", 9, history: Entry(4)),
            "garbage" => "{ not json",
            "newerSchema" => Json(Name, PlayerRecordFixture.Seed, schema: 2, history: Entry(4)),
            "unknownSchema" => Json(Name, PlayerRecordFixture.Seed, schema: 0, history: Entry(4)),
            _ => Json(Name, PlayerRecordFixture.Seed, history: "\"oops\"")
        };
        File.WriteAllText(path, old);
        var occupant = storage.CaptureReplacement(1);
        byte[] next = (byte[])original.Clone();
        next[^1] ^= 1;
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));
        sidecar.AddQuestHistory(new(1, QuestReward.Strength, 3, 5));

        // Act.
        storage.UpdateSlot(new PlayerRecord(next), occupant, sidecar);

        // Assert.
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(next);
        sidecar.QuestHistory.ShouldBe([new QuestHistoryEntry(1, QuestReward.Strength, 3, 5)]);
        SlotSidecar.Parse(File.ReadAllBytes(path), new SlotIdentity(Name, PlayerRecordFixture.Seed), out var written)
            .ShouldBe(SidecarStatus.Usable);
        written!.QuestHistory.ShouldBe([new QuestHistoryEntry(1, QuestReward.Strength, 3, 5)]);
        ((int)JsonNode.Parse(File.ReadAllText(path))!["schemaVersion"]!).ShouldBe(1);
        File.ReadAllText(path + ".bak").ShouldBe(old);
    }

    [Fact]
    public void UpdateSlot_RecordBytesStayExactAndSidecarSitsBesideIt()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 3, original);
        var occupant = storage.CaptureReplacement(3);
        var sidecar = storage.ReadSidecar(3, new PlayerRecord(original));
        sidecar.AddQuestHistory(new(2, QuestReward.Gem, 0, 77));
        byte[] next = (byte[])original.Clone();
        next[0x40] = 0x55;

        // Act.
        storage.UpdateSlot(new PlayerRecord(next), occupant, sidecar);
        var reloaded = storage.ReadSidecar(3, new PlayerRecord(next));

        // Assert.
        File.ReadAllBytes(RecordPath(storage, 3)).Length.ShouldBe(PlayerRecord.Size);
        File.ReadAllBytes(RecordPath(storage, 3)).ShouldBe(next);
        File.Exists(SidecarPath(storage, 3)).ShouldBeTrue();
        reloaded.QuestHistory.ShouldBe([new QuestHistoryEntry(2, QuestReward.Gem, 0, 77)]);
        var root = JsonNode.Parse(File.ReadAllText(SidecarPath(storage, 3)))!;
        ((int)root["schemaVersion"]!).ShouldBe(1);
        ((string)root["identity"]!["name"]!).ShouldBe(Name);
        ((int)root["identity"]!["seed"]!).ShouldBe(PlayerRecordFixture.Seed);
    }

    [Fact]
    public void UpdateSlot_UnknownSections_RoundTripAndPreviousVersionIsRetained()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string written = Json(Name, PlayerRecordFixture.Seed, history: Entry(4),
            extra: """, "notes": { "levels": [1, 2, 3] }, "future": "kept" """);
        File.WriteAllText(path, written);
        var occupant = storage.CaptureReplacement(1);
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));
        sidecar.AddQuestHistory(new(6, QuestReward.Gem, 2, 9));

        // Act.
        storage.UpdateSlot(new PlayerRecord(original), occupant, sidecar);

        // Assert.
        var root = JsonNode.Parse(File.ReadAllText(path))!;
        root["notes"]!["levels"]!.ToJsonString().ShouldBe("[1,2,3]");
        ((string)root["future"]!).ShouldBe("kept");
        root["questHistory"]!.AsArray().Count.ShouldBe(2);
        storage.ReadSidecar(1, new PlayerRecord(original)).QuestHistory.Count.ShouldBe(2);
        File.ReadAllText(path + ".bak").ShouldBe(written);
    }

    [Fact]
    public void UpdateSlot_BlockedRecordBackup_ThrowsAndLeavesBothFiles()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string written = Json(Name, PlayerRecordFixture.Seed, history: Entry(4));
        File.WriteAllText(path, written);
        Directory.CreateDirectory(RecordPath(storage, 1) + ".bak");
        var occupant = storage.CaptureReplacement(1);
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));
        sidecar.AddQuestHistory(new(6, QuestReward.Gem, 2, 9));
        byte[] next = (byte[])original.Clone();
        next[^1] ^= 1;

        // Act.
        var failure = Should.Throw<IOException>(() => storage.UpdateSlot(new PlayerRecord(next), occupant, sidecar));

        // Assert.
        failure.ShouldNotBeNull();
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(original);
        File.ReadAllText(path).ShouldBe(written);
        Directory.GetFileSystemEntries(storage.ActiveDirectory).Length.ShouldBe(3);
    }

    [Fact]
    public void UpdateSlot_RecordRenameFails_RestoresThePreviousSidecar()
    {
        // The final rename is made to fail by holding the record open without share-delete, which Windows enforces.
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("Needs Windows share-mode enforcement.");
        }

        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string written = Json(Name, PlayerRecordFixture.Seed, history: Entry(4));
        File.WriteAllText(path, written);
        var occupant = storage.CaptureReplacement(1);
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));
        sidecar.AddQuestHistory(new(6, QuestReward.Gem, 2, 9));
        byte[] next = (byte[])original.Clone();
        next[^1] ^= 1;

        // Act.
        using (new FileStream(RecordPath(storage, 1), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            _ = Should.Throw<Exception>(() => storage.UpdateSlot(new PlayerRecord(next), occupant, sidecar));
        }

        // Assert.
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(original);
        File.ReadAllText(path).ShouldBe(written);
        Directory.GetFileSystemEntries(storage.ActiveDirectory).Where(entry => entry.EndsWith(".tmp", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void UpdateSlot_RecordRenameFailsWithNoPriorSidecar_LeavesNoSidecar()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("Needs Windows share-mode enforcement.");
        }

        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        var occupant = storage.CaptureReplacement(1);
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));

        // Act.
        using (new FileStream(RecordPath(storage, 1), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            _ = Should.Throw<Exception>(() => storage.UpdateSlot(new PlayerRecord(original), occupant, sidecar));
        }

        // Assert.
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(original);
        File.Exists(SidecarPath(storage, 1)).ShouldBeFalse();
    }

    [Fact]
    public void UpdateSlot_SidecarPathIsADirectory_StillSavesRecordAndLeavesItAlone()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        Directory.CreateDirectory(SidecarPath(storage, 1));
        var occupant = storage.CaptureReplacement(1);
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));
        sidecar.AddQuestHistory(new(1, QuestReward.Strength, 3, 5));
        byte[] next = (byte[])original.Clone();
        next[^1] ^= 1;

        // Act.
        storage.UpdateSlot(new PlayerRecord(next), occupant, sidecar);

        // Assert.
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(next);
        Directory.Exists(SidecarPath(storage, 1)).ShouldBeTrue();
        Directory.GetFileSystemEntries(SidecarPath(storage, 1)).ShouldBeEmpty();
    }

    [Fact]
    public void UpdateSlot_SidecarLocked_StillSavesRecordAndLeavesItAlone()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip("Needs Windows share-mode enforcement.");
        }

        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string written = Json(Name, PlayerRecordFixture.Seed, history: Entry(4));
        File.WriteAllText(path, written);
        var occupant = storage.CaptureReplacement(1);
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));
        byte[] next = (byte[])original.Clone();
        next[^1] ^= 1;

        // Act.
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            storage.UpdateSlot(new PlayerRecord(next), occupant, sidecar);
        }

        // Assert.
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(next);
        File.ReadAllText(path).ShouldBe(written);
    }

    [Fact]
    public void UpdateSlot_SidecarPublishFails_LeavesRecordAndSidecarIntact()
    {
        // Arrange: a directory where the sidecar backup belongs makes the publish step fail.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string written = Json(Name, PlayerRecordFixture.Seed, history: Entry(4));
        File.WriteAllText(path, written);
        Directory.CreateDirectory(path + ".bak");
        var occupant = storage.CaptureReplacement(1);
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(original));
        sidecar.AddQuestHistory(new(6, QuestReward.Gem, 2, 9));
        byte[] next = (byte[])original.Clone();
        next[^1] ^= 1;

        // Act.
        _ = Should.Throw<IOException>(() => storage.UpdateSlot(new PlayerRecord(next), occupant, sidecar));

        // Assert: only the record's own previous version may have been refreshed (U1-07).
        File.ReadAllBytes(RecordPath(storage, 1)).ShouldBe(original);
        File.ReadAllText(path).ShouldBe(written);
        Directory.GetFileSystemEntries(storage.ActiveDirectory).Where(entry => entry.EndsWith(".tmp", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void WriteSlot_ReplacedCharacter_StartsFreshAndKeepsOldSidecarWithPreviousRecord()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        Seed(storage, 1, original);
        string path = SidecarPath(storage, 1);
        string written = Json(Name, PlayerRecordFixture.Seed, history: Entry(4));
        File.WriteAllText(path, written);
        byte[] replacement = (byte[])original.Clone(); // Same name and seed: identity alone must not revive the history.

        // Act.
        storage.WriteSlot(1, new PlayerRecord(replacement), SlotWriteDisposition.ReplaceConfirmed,
            storage.CaptureReplacement(1));
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(replacement));

        // Assert. A fresh, empty sidecar is written for the new character (#160).
        AssertEmptySidecar(path, Name, PlayerRecordFixture.Seed);
        File.ReadAllText(path + ".bak").ShouldBe(written);
        File.ReadAllBytes(RecordPath(storage, 1) + ".bak").ShouldBe(original);
        sidecar.QuestHistory.ShouldBeEmpty();
    }

    [Fact]
    public void WriteSlot_NewCharacterInEmptySlot_OverwritesStraySidecarWithAnEmptyOne()
    {
        // Arrange.
        var storage = CreateStorage();
        string path = SidecarPath(storage, 2);
        string stray = Json("Gone", 1, history: Entry(2));
        File.WriteAllText(path, stray);

        // Act.
        storage.WriteSlot(2, new PlayerRecord(PlayerRecordFixture.Create()), SlotWriteDisposition.CreateNew);

        // Assert.
        AssertEmptySidecar(path, Name, PlayerRecordFixture.Seed);
        File.ReadAllText(path + ".bak").ShouldBe(stray);
        storage.ReadSidecar(2, new PlayerRecord(PlayerRecordFixture.Create())).QuestHistory.ShouldBeEmpty();
    }

    [Fact]
    public void WriteSlot_NewCharacterInEmptySlot_CreatesAnEmptySidecar()
    {
        // Arrange.
        var storage = CreateStorage();
        string path = SidecarPath(storage, 2);

        // Act.
        storage.WriteSlot(2, new PlayerRecord(PlayerRecordFixture.Create()), SlotWriteDisposition.CreateNew);

        // Assert.
        AssertEmptySidecar(path, Name, PlayerRecordFixture.Seed);
        File.Exists(path + ".bak").ShouldBeFalse();
    }

    private static void AssertEmptySidecar(string path, string name, ushort seed)
    {
        SlotSidecar.Parse(File.ReadAllBytes(path), new SlotIdentity(name, seed), out var sidecar).ShouldBe(SidecarStatus.Usable);
        sidecar!.QuestHistory.ShouldBeEmpty();
        JsonNode.Parse(File.ReadAllText(path))!.AsObject().Select(p => p.Key).ShouldBe(["schemaVersion", "identity"]);
    }

    [Theory]
    [InlineData(33, 0x3c, QuestReward.Strength, 12, 1)]
    [InlineData(34, 0x3e, QuestReward.Gem, 0, 2)]
    public void Reward_GivenByKing_IsRecordedAndSavedWithTheSlot(int location, int questOffset, QuestReward reward,
        int value, int castle)
    {
        // Arrange.
        const int slot = 2;
        var storage = CreateStorage();
        var (x, y) = InteriorDataFixture.At(location);
        byte[] player = InteriorDataFixture.Player(x, y);
        WriteWord(player, 0xaa, 0);
        WriteWord(player, questOffset, 1); // Done, not yet reported.
        Seed(storage, slot, player);
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(location - 1) % 2 * 38 * 18 + 9] = 0x3e; // The fixture throne marker at the entry.
        byte[] ReadAsset(string file, int _) => file switch
        {
            "TCD.BIN" => layouts,
            "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
            _ => DungeonDataFixture.ReadAsset(file)
        };
        var handoff = new OutHandoff(VideoAdapter.Ega, slot);
        var session = OutSession.Start(handoff, storage, ReadAsset, DungeonDataFixture.Clock);

        // Act.
        _ = InteriorDataFixture.Enter(session);
        _ = session.Interact('T');
        while (session.IsAnimating)
        {
            _ = session.AdvanceDosTimerTick();
        }

        _ = session.Interact(' ');
        var inMemory = session.QuestHistory.ToArray();
        _ = session.Move(OutDirection.West);
        string? problem = session.Save();
        var reloaded = OutSession.Start(handoff, storage, ReadAsset, DungeonDataFixture.Clock);

        // Assert.
        problem.ShouldBeNull();
        var entry = inMemory.ShouldHaveSingleItem();
        entry.Castle.ShouldBe(castle);
        entry.Reward.ShouldBe(reward);
        entry.Value.ShouldBe(value);
        reloaded.QuestHistory.ShouldBe(inMemory);
        File.ReadAllBytes(RecordPath(storage, slot)).Length.ShouldBe(PlayerRecord.Size);
        BinaryPrimitives.ReadInt16LittleEndian(File.ReadAllBytes(RecordPath(storage, slot)).AsSpan(questOffset)).ShouldBe((short)0);
    }

    [Fact]
    public void Save_WithoutReward_WritesAnEmptySidecarForTheCharacter()
    {
        // Arrange.
        var storage = CreateStorage();
        Seed(storage, 1, PlayerRecordFixture.Create());
        var gen = new GenSession(new(VideoAdapter.Ega, null), storage);
        gen.PressKey('B').ShouldBeTrue();
        gen.PressKey('1').ShouldBeTrue();
        var session = OutSession.Start(gen.Handoff.ShouldBeOfType<OutHandoff>(), storage, (file, _) =>
            file == "EGATILES.BIN" ? OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega) : OverworldDataFixture.CreateMap(),
            DungeonDataFixture.Clock);

        // Act.
        string? problem = session.Save();

        // Assert.
        problem.ShouldBeNull();
        var root = JsonNode.Parse(File.ReadAllText(SidecarPath(storage, 1)))!;
        ((int)root["schemaVersion"]!).ShouldBe(1);
        root["questHistory"].ShouldBeNull();
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    private static string Entry(int castle) =>
        $$"""[{ "castle": {{castle}}, "reward": "strength", "value": 2, "turns": 10 }]""";

    private static string Json(string name, int seed, int schema = 1, string? history = null, string extra = "")
    {
        var builder = new StringBuilder()
            .Append(System.Globalization.CultureInfo.InvariantCulture,
                $$"""{ "schemaVersion": {{schema}}, "identity": { "name": "{{name}}", "seed": {{seed}} }""");
        if (history is not null)
        {
            builder.Append(", \"questHistory\": ").Append(history);
        }

        return builder.Append(extra).Append(" }").ToString();
    }

    private PlayerSlotStorage CreateStorage()
    {
        string root = ResolveTestPath(_scratch);
        string install = Directory.CreateDirectory(Path.Combine(root, "Install")).FullName;
        string saves = Directory.CreateDirectory(Path.Combine(root, "Saves")).FullName;
        return new(saves, install);
    }

    private static string ResolveTestPath(DirectoryInfo info)
    {
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
        {
            return ResolveTestPath(target);
        }

        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    private static string RecordPath(PlayerSlotStorage storage, int slot) =>
        Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot));

    private static string SidecarPath(PlayerSlotStorage storage, int slot) => RecordPath(storage, slot) + ".json";

    private static void Seed(PlayerSlotStorage storage, int slot, byte[] bytes) =>
        File.WriteAllBytes(RecordPath(storage, slot), bytes);

    private static void WriteWord(byte[] bytes, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);
}
