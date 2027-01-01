namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;

public sealed class UpdateSlotTests : PlayerSlotStorageTestsBase
{
    [Theory]
    [InlineData("foreign")]
    [InlineData("garbage")]
    [InlineData("newerSchema")]
    [InlineData("unknownSchema")]
    [InlineData("badHistory")]
    public void UpdateSlot_GivenAnUnusableSidecar_ShouldOverwriteItWithACleanCurrentFile(string problem)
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
    public void UpdateSlot_GivenARecord_ShouldKeepRecordBytesExactAndPlaceTheSidecarBesideIt()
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
    public void UpdateSlot_GivenUnknownSections_ShouldRoundTripThemAndRetainThePreviousVersion()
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
    public void UpdateSlot_GivenABlockedRecordBackup_ShouldThrowAndLeaveBothFiles()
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
    public void UpdateSlot_GivenTheRecordRenameFails_ShouldRestoreThePreviousSidecar()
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
    public void UpdateSlot_GivenTheRecordRenameFailsWithNoPriorSidecar_ShouldLeaveNoSidecar()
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
    public void UpdateSlot_GivenTheSidecarPathIsADirectory_ShouldStillSaveTheRecordAndLeaveItAlone()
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
    public void UpdateSlot_GivenALockedSidecar_ShouldStillSaveTheRecordAndLeaveItAlone()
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
    public void UpdateSlot_GivenTheSidecarPublishFails_ShouldLeaveTheRecordAndSidecarIntact()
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
}
