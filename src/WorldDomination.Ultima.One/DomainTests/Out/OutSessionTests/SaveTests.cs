using WorldDomination.Ultima.One.DomainTests.Saves.CharacterSlotEditorTests;
using WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// <para>
/// The in-game overlay (a running OUT session saved on Q) and the launcher (the slot rewritten directly) share one apply function, so the same
/// edit gives the same record, the same sidecar and the same identity (U1-18, #165).
/// </para>
/// <para>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</para>
/// </summary>
public sealed class SaveTests : OutSessionTestsBase
{
    [Fact]
    public void Save_GivenAnEarnedGem_ShouldWriteAndReloadFourGemWordsInTheSelectedSlot()
    {
        // Arrange.
        const int slot = 2, redGem = 0x4c, gemBytes = 8;
        var storage = CreateStorage();
        var (x, y) = InteriorDataFixture.At(34);
        byte[] player = InteriorDataFixture.Player(x, y);
        WriteWord(player, 0xaa, 0);
        WriteWord(player, 0x3e, 1); // Quest 2 completed, not yet reported.
        WriteWord(player, redGem + 2, 1);
        WriteWord(player, redGem + 4, 2);
        WriteWord(player, redGem + 6, 3);
        string selected = Seed(storage, slot, player);
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[38 * 18 + 9] = 0x3e; // Place the fixture throne marker at the entry.
        byte[] ReadAsset(string file, int _) => file switch
        {
            "TCD.BIN" => layouts,
            "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
            _ => DungeonDataFixture.ReadAsset(file)
        };
        var handoff = new OutHandoff(VideoAdapter.Ega, slot);
        var session = OutSession.Start(handoff, storage, ReadAsset, DungeonDataFixture.Clock);
        byte[] expected = player.AsSpan(redGem, gemBytes).ToArray();
        WriteWord(expected, 0, 1);

        // Act.
        _ = InteriorDataFixture.Enter(session);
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

    [Fact]
    public void Save_GivenAnOverlayEditAndALauncherEdit_ShouldWriteByteIdenticalRecordsAndSidecars()
    {
        // Arrange.
        var overlayStorage = Seeded("overlay");
        var launcherStorage = Seeded("launcher");
        var session = Start(overlayStorage);
        var edit = BigEdit();

        // Act.
        var inGame = session.EditCharacter(edit);
        bool pendingBeforeSave = session.HasUnsavedCharacterEdits;
        string? problem = session.Save();
        var viaLauncher = CharacterSlotEditor.Edit(launcherStorage, 1, edit);

        // Assert.
        inGame.ShouldBeOfType<CharacterEditResult.Applied>();
        viaLauncher.ShouldBeOfType<CharacterEditResult.Applied>();
        pendingBeforeSave.ShouldBeTrue();
        problem.ShouldBeNull();
        session.HasUnsavedCharacterEdits.ShouldBeFalse();
        byte[] fromOverlay = File.ReadAllBytes(RecordPath(overlayStorage));
        byte[] fromLauncher = File.ReadAllBytes(RecordPath(launcherStorage));
        fromOverlay.Length.ShouldBe(PlayerRecord.Size);
        fromOverlay.ShouldBe(fromLauncher);
        File.ReadAllText(RecordPath(overlayStorage) + ".json").ShouldBe(File.ReadAllText(RecordPath(launcherStorage) + ".json"));
        SlotIdentity.From(new PlayerRecord(fromOverlay)).ShouldBe(SlotIdentity.From(new PlayerRecord(CharacterSlotEditorTestsBase.Character())));
        overlayStorage.ReadSidecar(1, new PlayerRecord(fromOverlay)).Identity.ShouldBe(new SlotIdentity("QA Walker", PlayerRecordFixture.Seed));
    }

    [Theory]
    [InlineData(false, 1, 200)]
    [InlineData(true, 2, 199)]
    public void Save_GivenALandmarkAcknowledged_ShouldWriteCampaignWordsAndThePreSaveTurn(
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
        // Landmark 48 is at (98,88) in the DS:18c8/191c table; its DS:3708 attribute is 3.
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            storage,
            (file, _) => DungeonDataFixture.ReadAsset(file),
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
    public void Save_GivenNoEdit_ShouldReproduceTheLoadedRecordByteForByte()
    {
        // Arrange.
        var storage = Seeded("control");
        byte[] original = File.ReadAllBytes(RecordPath(storage));
        var session = Start(storage);

        // Act.
        string? problem = session.Save();

        // Assert. The control for the parity test: only the edit differs from a plain Q.
        problem.ShouldBeNull();
        File.ReadAllBytes(RecordPath(storage)).ShouldBe(original);
    }

    [Fact]
    public void Save_GivenTheFoodCounterRoute_ShouldWritePurchaseAndExitTurn()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = InteriorDataFixture.Player(OutTradeFixture.Town);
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
        _ = InteriorDataFixture.EnterEmpty(session);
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

    [Theory]
    [InlineData(9, "Arnold", OutZone.Town, OutDirection.South)]
    [InlineData(33, "The Castle of Lord British", OutZone.Castle, OutDirection.West)]
    public void Save_GivenATownOrCastleRefusalThenExit_ShouldWriteOnlyOutdoors(
        int location,
        string name,
        OutZone zone,
        OutDirection exitDirection)
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = InteriorDataFixture.Player(location);
        WriteWord(original, 0x32, 0); // This record seed rolls no overworld spawn after the exit.
        string selected = Seed(storage, 2, original);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            storage,
            (file, _) => file switch
            {
                "TCD.BIN" => InteriorDataFixture.Layouts(),
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                _ => DungeonDataFixture.ReadAsset(file)
            }, DungeonDataFixture.Clock);
        byte[] expected = (byte[])original.Clone();
        WriteTurns(expected, PlayerRecordFixture.Turns + 3);

        // Act.
        var entry = InteriorDataFixture.Enter(session);
        var refusal = session.Save();
        byte[] whileInside = File.ReadAllBytes(selected);
        bool backupWhileInside = File.Exists(selected + ".bak");
        var exit = session.Move(exitDirection);
        var save = session.Save();

        // Assert.
        entry.ShouldBe(new OutEnterResult.Entered(zone, name));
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
    public void Save_GivenADungeonRefusalAndExit_ShouldPreserveVehicleAndSelectedSlotBytes(bool attemptInside, uint savedTurns)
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
    public void Save_GivenADungeonKillThenExit_ShouldPersistOnlyRewardsAndThePreSaveTurn()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = DungeonDataFixture.Player();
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
        _ = DungeonDataFixture.MonsterAhead(session, 4, 1); // A one-hit bat ahead of the entry, after both passes.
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
    public void Save_GivenFoodExpiresOnItsTurn_ShouldWriteOnlyThePreTickSnapshot()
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
    public void Save_GivenAWestMoveAcrossTheSeam_ShouldWriteTheExactRecordAndReloadThroughGen()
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
        int entryCount = RecordEntryCount(storage);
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
    public void Save_GivenACommandSequence_ShouldPersistPreQTurnsAndKeepPlaying(string commands, uint savedTurns)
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
        int entryCount = RecordEntryCount(storage);

        // Assert.
        failedSaves.ShouldBe(0);
        failedMoves.ShouldBe(0);
        persistedTurns.ShouldBe(savedTurns);
        turns.ShouldBe((uint)commands.Length);
        inUseExists.ShouldBeFalse();
        entryCount.ShouldBe(2);
    }

    [Fact]
    public void Save_GivenTheOccupantChangesDuringAssetLoad_ShouldNotAdoptTheReplacement()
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

    [Fact]
    public void Save_GivenASaveThenStartingAgain_ShouldReloadTheSameMap()
    {
        // Arrange.
        var (session, storage, handoff) = StartInDungeon();
        _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        _ = session.NavigateDungeon(DungeonCommand.TurnAround);
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        var inMemory = session.DungeonMaps.ShouldHaveSingleItem();

        // Act.
        string? problem = session.Save();
        var reloaded = OutSession.Start(handoff, storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);
        var map = reloaded.DungeonMaps.ShouldHaveSingleItem();

        // Assert.
        problem.ShouldBeNull();
        (map.EntranceX, map.EntranceY, map.Level).ShouldBe((inMemory.EntranceX, inMemory.EntranceY, inMemory.Level));
        for (int y = 0; y < DungeonMap.Size; y++)
        {
            for (int x = 0; x < DungeonMap.Size; x++)
            {
                map.At(x, y).ShouldBe(inMemory.At(x, y));
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Save_GivenTheSlotChangesAfterwards_ShouldRejectAVacancyOrADifferentOccupant(bool replace)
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
        int entryCount = RecordEntryCount(storage);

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
    public void Save_GivenABlockedBackup_ShouldReportFailureAndLeaveTheSlotIntact()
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
    public void Save_GivenNoReward_ShouldWriteAnEmptySidecarForTheCharacter()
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
        var root = JsonNode.Parse(File.ReadAllText(PlayerSlotStorageTestsBase.SidecarPath(storage, 1)))!;
        ((int)root["schemaVersion"]!).ShouldBe(1);
        root["questHistory"].ShouldBeNull();
    }

    [Fact]
    public void Save_GivenAVisibleEnemy_ShouldRunExactlyOneMainKeyPollBeforeTheActorTurn()
    {
        // Arrange.
        byte[] record = Player();
        Word(record, 0x32, SeedAtFixtureMidnight + 1);
        AddObject(record, 1, 19, 58, 22, 10);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        string? result = session.Save();

        // Assert.
        result.ShouldBe("Save writing is not available.");
        session.Turns.ShouldBe(StartingTurns + 1);
        session.HitPoints.ShouldBe(137); // Animation, spawn check, hit roll, then 13 damage.
    }
}
