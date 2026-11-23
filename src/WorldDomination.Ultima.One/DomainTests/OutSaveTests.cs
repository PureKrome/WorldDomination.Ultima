using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutSaveTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-out-save-");

    [Fact]
    public void Save_EarnedGem_WritesAndReloadsFourGemWordsInSelectedSlot()
    {
        // Arrange.
        const int slot = 2, redGem = 0x4c, gemBytes = 8;
        var storage = CreateStorage();
        byte[] player = InteriorDataFixture.Player(39, 39);
        WriteWord(player, 0xaa, 0);
        WriteWord(player, 0x3e, 1); // Quest 2 completed, not yet reported.
        WriteWord(player, redGem + 2, 1);
        WriteWord(player, redGem + 4, 2);
        WriteWord(player, redGem + 6, 3);
        string selected = Seed(storage, slot, player);
        byte[] exe = InteriorDataFixture.Executable(
            34,
            39,
            39,
            layout: 1);
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[38 * 18 + 9] = 0x3e; // Place the fixture throne marker at the entry.
        byte[] ReadAsset(string file, int _) => file switch
        {
            "OUT.EXE" => exe,
            "TCD.BIN" => layouts,
            "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
            _ => DungeonDataFixture.ReadAsset(file)
        };
        var handoff = new OutHandoff(VideoAdapter.Ega, slot);
        var session = OutSession.Start(handoff, storage, ReadAsset, DungeonDataFixture.Clock);
        byte[] expected = player.AsSpan(redGem, gemBytes).ToArray();
        WriteWord(expected, 0, 1);

        // Act.
        _ = session.Enter();
        _ = session.Interact('T');
        while (session.IsAnimating)
        {
            _ = session.AdvanceDosTimerTick(); // 7738 waits ac2b(10) before ab39 takes the key.
        }

        _ = session.Interact(' ');
        _ = session.Move(OutDirection.West);
        string? problem = session.Save();
        byte[] committed = File.ReadAllBytes(selected);
        var reloaded = OutSession.Start(handoff, storage, ReadAsset, DungeonDataFixture.Clock).CaptureTransfer().Record;

        // Assert.
        problem.ShouldBeNull();
        committed.AsSpan(redGem, gemBytes).ToArray().ShouldBe(expected);
        reloaded.Bytes.Slice(redGem, gemBytes).ToArray().ShouldBe(expected);
    }

    [Theory]
    [InlineData(false, 1, 200)]
    [InlineData(true, 2, 199)]
    public void Save_LandmarkAcknowledged_WritesCampaignWordsAndPreSaveTurn(
        bool revisit,
        uint expectedTurn,
        int expectedFood)
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] player = InteriorDataFixture.Player(98, 88);
        WriteWord(player, 0xaa, 0);
        WriteWord(player, 0x3c, ushort.MaxValue);
        WriteWord(player, 0x1c, 10);
        WriteTurns(player, 0);
        string selected = Seed(storage, 2, player);
        byte[] exe = DungeonDataFixture.Create(48, 98, 88);
        WriteWord(exe, 0xd680 + 0x307c + 2 * 48, 0x3200);
        WriteWord(exe, 0xd680 + 0x3708 + 2 * 7, 3);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            storage,
            (file, _) => file == "OUT.EXE" ? exe : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);

        // Act.
        var result = session.Enter();
        uint awaiting = session.Turns;
        string? blocked = session.Save();
        _ = session.Interact(' ');
        if (revisit)
        {
            _ = session.Enter();
            _ = session.Interact(' ');
        }

        string? problem = session.Save();
        _ = session.Pass();
        byte[] saved = File.ReadAllBytes(selected);

        // Assert.
        result.ShouldBeOfType<OutEnterResult.Landmark>();
        awaiting.ShouldBe(0u);
        blocked.ShouldBe("Finish the current prompt first.");
        problem.ShouldBeNull();
        session.Turns.ShouldBe(expectedTurn + 2);
        BinaryPrimitives.ReadInt16LittleEndian(saved.AsSpan(0x3c)).ShouldBe((short)1);
        BinaryPrimitives.ReadUInt16LittleEndian(saved.AsSpan(0x1c)).ShouldBe((ushort)11);
        BinaryPrimitives.ReadUInt16LittleEndian(saved.AsSpan(0xa8)).ShouldBe((ushort)7);
        BinaryPrimitives.ReadUInt32LittleEndian(saved.AsSpan(0xac)).ShouldBe(expectedTurn);
        BinaryPrimitives.ReadUInt16LittleEndian(saved.AsSpan(0x28)).ShouldBe((ushort)expectedFood);
    }

    [Fact]
    public void Save_FoodCounterRoute_WritesPurchaseAndExitTurn()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = InteriorDataFixture.Player(39, 39);
        WriteWord(original, 0x22, 25);
        WriteWord(original, 0x24, 500);
        WriteWord(original, 0xaa, 0);
        WriteTurns(original, 0);
        string selected = Seed(storage, 2, original);
        byte[] layouts = new byte[10 * 38 * 18];
        layouts.AsSpan(2 * 38 * 18, 38 * 18).Fill(1);
        layouts[(2 * 38 + 23) * 18 + 11] = 0x38;
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            storage,
            (file, _) => file switch
            {
                "OUT.EXE" => OutTradeTests.TownExecutable(),
                "TCD.BIN" => layouts,
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        byte[] expected = (byte[])original.Clone();
        WriteWord(expected, 0x24, 496);
        WriteWord(expected, 0x28, 210);
        WriteTurns(expected, 23);

        // Act.
        _ = session.Enter();
        _ = session.Move(OutDirection.East);
        MoveTimes(session, OutDirection.North, 6);
        MoveTimes(session, OutDirection.East, 3);
        var counter = session.InteriorPosition;
        foreach (char key in "TB1\r ")
        {
            _ = session.Interact(key);
        }

        MoveTimes(session, OutDirection.West, 3);
        MoveTimes(session, OutDirection.South, 6);
        _ = session.Move(OutDirection.West);
        var exit = session.Move(OutDirection.South);
        var problem = session.Save();

        // Assert.
        counter.ShouldBe((23, 11));
        exit.ShouldBe(OutMoveResult.ExitedInterior);
        problem.ShouldBeNull();
        File.ReadAllBytes(selected).ShouldBe(expected);
        File.ReadAllBytes(selected + ".bak").ShouldBe(original);
    }

    private static void MoveTimes(
        OutSession session,
        OutDirection direction,
        int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            _ = session.Move(direction);
        }
    }

    [Theory]
    [InlineData(9, 2, OutZone.Town, OutDirection.South)]
    [InlineData(33, 0, OutZone.Castle, OutDirection.West)]
    public void Save_TownOrCastleRefusalThenExit_WritesOnlyOutdoors(
        int location,
        int layout,
        OutZone zone,
        OutDirection exitDirection)
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = InteriorDataFixture.Player(88, 80);
        string selected = Seed(storage, 2, original);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            storage,
            (file, _) => file switch
            {
                "OUT.EXE" => InteriorDataFixture.Executable(
                    location,
                    88,
                    80,
                    layout),
                "TCD.BIN" => InteriorDataFixture.Layouts(),
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                _ => DungeonDataFixture.ReadAsset(file)
            });
        byte[] expected = (byte[])original.Clone();
        WriteTurns(expected, PlayerRecordFixture.Turns + 3);

        // Act.
        var entry = session.Enter();
        var refusal = session.Save();
        byte[] whileInside = File.ReadAllBytes(selected);
        bool backupWhileInside = File.Exists(selected + ".bak");
        var exit = session.Move(exitDirection);
        var save = session.Save();

        // Assert.
        entry.ShouldBe(new OutEnterResult.Entered(zone, "QA Interior"));
        refusal.ShouldBe(OutText.QuitWord + OutText.OutdoorsOnly);
        whileInside.ShouldBe(original);
        backupWhileInside.ShouldBeFalse();
        exit.ShouldBe(OutMoveResult.ExitedInterior);
        save.ShouldBeNull();
        File.ReadAllBytes(selected).ShouldBe(expected);
        File.ReadAllBytes(selected + ".bak").ShouldBe(original);
    }

    [Theory]
    [InlineData(false, 102u)]
    [InlineData(true, 103u)]
    public void Save_DungeonRefusalAndExit_PreservesVehicleAndSelectedSlotBytes(bool attemptInside, uint savedTurns)
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        WriteWord(original, 0x30, 2); // Cart.
        WriteWord(original, 0x32, 0);
        WriteWord(original, 0x34, 48);
        WriteWord(original, 0x36, 11);
        WriteWord(original, 0xb4, 12);
        WriteWord(original, 0xb8, 48);
        WriteWord(original, 0xba, 11);
        WriteTurns(original, 100);
        string selected = Seed(storage, 2, original);
        byte[] untouched = PlayerRecordFixture.Create();
        string other = Seed(storage, 4, untouched);
        byte[] tiles = OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega);
        tiles.AsSpan(0, 128).Clear(); // Make the overworld water phase invisible in this test.
        tiles[12 * 128] = 0x80;
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            storage,
            (file, _) => file switch
            {
                "OUT.EXE" => DungeonDataFixture.Create(49, 48, 11),
                "EGATILES.BIN" => tiles,
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        byte[] beforeView = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        byte[] afterView = new byte[beforeView.Length];
        session.DrawView(beforeView);
        byte[] expected = (byte[])original.Clone();
        WriteTurns(expected, savedTurns);

        // Act.
        session.EnterDungeon();
        var refusal = attemptInside ? session.Save() : null;
        byte[] whileInside = File.ReadAllBytes(selected);
        bool backupWhileInside = File.Exists(selected + ".bak");
        var exit = session.NavigateDungeon(DungeonCommand.Climb);
        var transfer = session.CaptureTransfer();
        session.DrawView(afterView);
        var save = session.Save();

        // Assert.
        refusal.ShouldBe(attemptInside ? OutText.QuitWord + OutText.OutdoorsOnly : null);
        whileInside.ShouldBe(original);
        backupWhileInside.ShouldBeFalse();
        exit.ShouldBe(DungeonCommandResult.Exited);
        session.Zone.ShouldBe(OutZone.Overworld);
        session.DungeonPosition.ShouldBeNull();
        session.Position.ShouldBe((48, 11));
        afterView.ShouldBe(beforeView);
        transfer.Handoff.ShouldBe(new OutHandoff(VideoAdapter.Ega, 2));
        transfer.Record.Bytes.ToArray().ShouldBe(expected);
        save.ShouldBeNull();
        File.ReadAllBytes(selected).ShouldBe(expected);
        File.ReadAllBytes(selected + ".bak").ShouldBe(original);
        File.ReadAllBytes(other).ShouldBe(untouched);
        session.Turns.ShouldBe(savedTurns + 1);
    }

    [Fact]
    public void Save_DungeonKillThenExit_PersistsOnlyRewardsAndPreSaveTurn()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        WriteWord(original, 0x18, 30);
        WriteWord(original, 0x1a, 50);
        string selected = Seed(storage, 2, original);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            storage,
            (file, _) => DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);
        byte[] expected = (byte[])original.Clone();
        WriteWord(expected, 0x16, 164);
        WriteWord(expected, 0x24, 6);
        WriteWord(expected, 0x26, 7);
        WriteTurns(expected, PlayerRecordFixture.Turns + 6);
        var kills = new List<int>();
        session.DungeonMonsterKilled += kills.Add;

        // Act.
        session.EnterDungeon();
        session.Pass();
        session.Pass();
        var kill = session.NavigateDungeon(DungeonCommand.Attack);
        var indoorSave = session.Save();
        byte[] whileInside = File.ReadAllBytes(selected);
        bool indoorBackup = File.Exists(selected + ".bak");
        int indoorHealth = session.HitPoints;
        var exit = session.NavigateDungeon(DungeonCommand.Climb);
        var outdoorSave = session.Save();

        // Assert.
        kill.ShouldBe(DungeonCommandResult.Killed);
        kills.ShouldBe([4]);
        indoorSave.ShouldBe(OutText.QuitWord + OutText.OutdoorsOnly);
        whileInside.ShouldBe(original);
        indoorBackup.ShouldBeFalse();
        indoorHealth.ShouldBe(150);
        exit.ShouldBe(DungeonCommandResult.Exited);
        outdoorSave.ShouldBeNull();
        File.ReadAllBytes(selected).ShouldBe(expected);
        File.ReadAllBytes(selected + ".bak").ShouldBe(original);
    }

    [Fact]
    public void Save_FoodExpiresOnItsTurn_WritesPreTickSnapshotOnly()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        WriteWord(original, 0xaa, 0);
        WriteWord(original, 0x28, 1);
        string selected = Seed(storage, 2, original);
        var session = Continue(storage, 2);
        byte[] expected = (byte[])original.Clone();
        WriteTurns(expected, PlayerRecordFixture.Turns + 1);

        // Act.
        session.Pass();
        string? save = session.Save();
        string? whileDead = session.Save();

        // Assert.
        save.ShouldBeNull();
        whileDead.ShouldNotBeNull();
        session.IsDead.ShouldBeTrue();
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 2);
        File.ReadAllBytes(selected).ShouldBe(expected);
        File.ReadAllBytes(selected + ".bak").ShouldBe(original);
    }

    [Fact]
    public void Save_WestAcrossSeam_WritesExactRecordAndReloadsThroughGen()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        WriteWord(original, 0xaa, 2); // Player, monster, parked horse.
        original[0x3b] = 0x9c;
        WriteWord(original, 0xb6, 2); // Player terrain is not changed by the move.
        original[0xc3] = 0xbb;
        WriteWord(original, 0xc4, 19);
        WriteWord(original, 0xc8, 4);
        WriteWord(original, 0xca, 1);
        original.AsSpan(0xd4, 16).Fill(0xa6);
        WriteWord(original, 0xd4, 11);
        WriteWord(original, 0xd8, 5);
        WriteWord(original, 0xda, 1);
        original[^1] = 0xed;
        string save = Seed(storage, 2, original);
        string other = Seed(storage, 1, PlayerRecordFixture.Create());
        string inUse = Path.Combine(storage.ActiveDirectory, "inuse.u1");
        File.WriteAllBytes(inUse, [0x34]);

        byte[] expected = (byte[])original.Clone();
        WriteWord(expected, 0x34, 167);
        WriteWord(expected, 0x36, 78);
        WriteWord(expected, 0xb8, 167);
        WriteWord(expected, 0xba, 78);
        WriteWord(expected, 0xaa, 1);
        WriteTurns(expected, PlayerRecordFixture.Turns + 1);
        original.AsSpan(0xd4, 16).CopyTo(expected.AsSpan(0xc4)); // Also remains at 0xd4.

        // Act.
        var session = Continue(storage, 2);
        var moveResult = session.Move(OutDirection.West);
        byte[] afterMove = File.ReadAllBytes(save);
        var saveResult = session.Save();
        byte[] saved = File.ReadAllBytes(save);
        byte[] backup = File.ReadAllBytes(save + ".bak");
        byte[] otherBytes = File.ReadAllBytes(other);
        byte[] inUseBytes = File.ReadAllBytes(inUse);
        int entryCount = Directory.GetFileSystemEntries(storage.ActiveDirectory).Length;
        uint turns = session.Turns;
        var restarted = Continue(storage, 2);
        var restartedPosition = restarted.Position;
        uint restartedTurns = restarted.Turns;
        byte[] restartedRecord = restarted.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        moveResult.ShouldBe(OutMoveResult.Moved);
        afterMove.ShouldBe(original); // No autosave.
        saveResult.ShouldBeNull();
        saved.ShouldBe(expected);
        backup.ShouldBe(original);
        otherBytes.ShouldBe(PlayerRecordFixture.Create());
        inUseBytes.ShouldBe(new byte[] { 0x34 });
        entryCount.ShouldBe(4);
        turns.ShouldBe(PlayerRecordFixture.Turns + 2);
        restartedPosition.ShouldBe((167, 78));
        restartedTurns.ShouldBe(PlayerRecordFixture.Turns + 1);
        restartedRecord.ShouldBe(expected);
    }

    [Theory]
    [InlineData("Q", 0u)]
    [InlineData("QQ", 1u)]
    [InlineData("EQ", 1u)]
    [InlineData("QEQ", 2u)]
    [InlineData("EQQ", 2u)] // The second save must recognize the changed bytes written by the first.
    public void Save_CommandSequence_PersistsPreQTurnsAndKeepsPlaying(string commands, uint savedTurns)
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        WriteTurns(original, 0);
        string save = Seed(storage, 1, original);
        var session = Continue(storage, 1, ClearEast);
        int failedSaves = 0;
        int failedMoves = 0;

        // Act.
        foreach (char command in commands)
        {
            if (command == 'Q')
            {
                if (session.Save() is not null)
                {
                    failedSaves++;
                }
            }
            else
            {
                if (session.Move(OutDirection.East) != OutMoveResult.Moved)
                {
                    failedMoves++;
                }
            }
        }

        uint persistedTurns = BinaryPrimitives.ReadUInt32LittleEndian(File.ReadAllBytes(save).AsSpan(0xac));
        uint turns = session.Turns;
        bool inUseExists = File.Exists(Path.Combine(storage.ActiveDirectory, "inuse.u1"));
        int entryCount = Directory.GetFileSystemEntries(storage.ActiveDirectory).Length;

        // Assert.
        failedSaves.ShouldBe(0);
        failedMoves.ShouldBe(0);
        persistedTurns.ShouldBe(savedTurns);
        turns.ShouldBe((uint)commands.Length);
        inUseExists.ShouldBeFalse();
        entryCount.ShouldBe(2);
    }

    [Fact]
    public void Save_OccupantChangesDuringAssetLoad_DoesNotAdoptReplacement()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 1, original);
        byte[] replacement = (byte[])original.Clone();
        replacement[^1] = 0x55;

        // Act.
        var session = Continue(storage, 1, _ => File.WriteAllBytes(save, replacement));
        byte[] captured = session.CaptureTransfer().Record.Bytes.ToArray();
        var saveResult = session.Save();
        byte[] saved = File.ReadAllBytes(save);
        string[] entries = Directory.GetFileSystemEntries(storage.ActiveDirectory);

        // Assert.
        captured.ShouldBe(original);
        saveResult.ShouldNotBeNull();
        saved.ShouldBe(replacement);
        entries.ShouldHaveSingleItem().ShouldBe(save);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Save_AfterSlotChanges_RejectsVacancyOrDifferentOccupant(bool replace)
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 2, original);
        var session = Continue(storage, 2);

        // Act.
        var firstSave = session.Save();
        if (replace)
        {
            byte[] other = (byte[])original.Clone();
            other[^1] ^= 1; // Same display name, different opaque contents.
            File.WriteAllBytes(save, other);
        }
        else
        {
            File.Delete(save);
        }

        var secondSave = session.Save();
        uint turns = session.Turns;
        bool saveExists = File.Exists(save);
        byte? replacedLastByte = replace ? File.ReadAllBytes(save)[^1] : null;
        byte[] backup = File.ReadAllBytes(save + ".bak");
        int entryCount = Directory.GetFileSystemEntries(storage.ActiveDirectory).Length;

        // Assert.
        firstSave.ShouldBeNull();
        secondSave.ShouldNotBeNull();
        turns.ShouldBe(PlayerRecordFixture.Turns + 2);
        saveExists.ShouldBe(replace);
        if (replace)
        {
            replacedLastByte.ShouldBe((byte)1);
        }

        backup.ShouldBe(original);
        entryCount.ShouldBe(replace ? 2 : 1);
    }

    [Fact]
    public void Save_BlockedBackup_ReportsFailureAndLeavesSlotIntact()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 1, original);
        Directory.CreateDirectory(save + ".bak");
        var session = Continue(storage, 1, ClearEast);

        // Act.
        var moveResult = session.Move(OutDirection.East);
        var saveResult = session.Save();
        byte[] saved = File.ReadAllBytes(save);
        int entryCount = Directory.GetFileSystemEntries(storage.ActiveDirectory).Length;
        var position = session.Position;
        uint turns = session.Turns;

        // Assert.
        moveResult.ShouldBe(OutMoveResult.Moved);
        saveResult.ShouldNotBeNull();
        saved.ShouldBe(original);
        entryCount.ShouldBe(2);
        position.ShouldBe((1, 1));
        turns.ShouldBe(PlayerRecordFixture.Turns + 2);
    }

    [Fact]
    public void ResumeFromTransfer_ReturnedRecord_ReentersWithoutReadingOrWritingSlots()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 4, original);
        var session = Continue(storage, 4, ClearEast);

        // Act.
        var firstMove = session.Move(OutDirection.East);
        var departure = session.CaptureTransfer();
        var secondMove = session.Move(OutDirection.East);
        byte[] returned = departure.Record.Bytes.ToArray();
        WriteTurns(returned, 901);
        returned[^1] = 0x41;
        session.ResumeFromTransfer(departure with { Record = new PlayerRecord(returned) });
        var position = session.Position;
        uint turns = session.Turns;
        string[] entries = Directory.GetFileSystemEntries(storage.ActiveDirectory);
        byte[] savedBeforeSave = File.ReadAllBytes(save);
        var saveResult = session.Save(); // Remains bound to the slot loaded before the transfer.
        byte[] savedAfterSave = File.ReadAllBytes(save);

        // Assert.
        firstMove.ShouldBe(OutMoveResult.Moved);
        departure.Handoff.ShouldBe(new OutHandoff(VideoAdapter.Ega, 4));
        departure.Record.Bytes.Length.ShouldBe(PlayerRecord.Size);
        secondMove.ShouldBe(OutMoveResult.Moved);
        position.ShouldBe((1, 1));
        turns.ShouldBe(901u);
        entries.ShouldHaveSingleItem().ShouldBe(save);
        savedBeforeSave.ShouldBe(original);
        saveResult.ShouldBeNull();
        savedAfterSave.ShouldBe(returned);
    }

    public void Dispose() => _scratch.Delete(recursive: true);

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

    private static string Seed(PlayerSlotStorage storage, int slot, byte[] bytes)
    {
        string path = Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot));
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private static OutSession Continue(PlayerSlotStorage storage, int slot, Action<byte[]>? prepareMap = null)
    {
        var gen = new GenSession(new(VideoAdapter.Ega, null), storage);
        gen.PressKey('B').ShouldBeTrue();
        gen.PressKey((char)('0' + slot)).ShouldBeTrue();
        return OutSession.Start(gen.Handoff.ShouldBeOfType<OutHandoff>(), storage, (file, _) =>
        {
            if (file == "EGATILES.BIN")
            {
                return OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega);
            }

            if (file == "OUT.EXE")
            {
                return DungeonDataFixture.Create();
            }

            file.ShouldBe("MAP.BIN");
            byte[] map = OverworldDataFixture.CreateMap();
            prepareMap?.Invoke(map);
            return map;
        });
    }

    private static void ClearEast(byte[] map)
    {
        map[84] = 0x11;
        map[85] = 0x10;
    }

    private static void WriteWord(byte[] bytes, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);

    private static void WriteTurns(byte[] bytes, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0xac), value);
}
