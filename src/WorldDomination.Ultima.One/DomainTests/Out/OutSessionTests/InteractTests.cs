using WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.CampaignFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.CommandZoneFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.DropFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutStatsFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutTradeFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.StealFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.TavernFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// <para>
/// OUT commands in zones where they only refuse or report: 5550 G, 559a H, 564b I, 581a K, 59d7 O, 7b4c V, 7cf2 U,
/// 7d6b X and 52ab E. The command table at CS:8f13 returns each of them to 9054, so every one takes a turn.
/// Synthetic data only.
/// </para>
/// <para>OUT 204d D)rop with the 1bc0 pence, 1ae4 castle, 1d71 weapon and 1edf armour branches. Synthetic data only.</para>
/// <para>OUT Z)tats (bfe6, bee7, be74, bf22, bf3d, be9d) and the Ready menu (b9e2, ba63). Synthetic data only.</para>
/// <para>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </para>
/// <para>OUT 5db1 S)teal, 5b8a caught check and the 7377 refusal. Synthetic layouts and actors with the DOS names.</para>
/// <para>OUT 622c (pub), 5ec9 (seduction, tips), 616f/619c (courtier test) and 32f8 (pub banner), against the ported DOS texts.</para>
/// </summary>
public sealed class InteractTests : OutSessionTestsBase
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    public void Interact_GivenAnOddCastleServiceAndARepeatedLandmark_ShouldReportOnlyTheMatchingQuest(int castle)
    {
        // Arrange.
        int quest = 0x3a + 2 * castle;
        int landmarkIndex = 8 - castle;
        int location = 32 + castle;
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(location));
        CampaignFixture.Word(player, 0x1c, 10);
        CampaignFixture.Word(player, 0xa8, landmarkIndex);
        var session = CampaignFixture.Start(player, CampaignFixture.Layout(location));

        // Act.
        _ = EnterCastle(session);
        _ = session.Interact('T'); // Not at the throne.
        string[] wrongTile = [.. session.TurnMessages];
        _ = session.Move(OutDirection.East);
        CampaignFixture.Keys(session, "TSx");
        bool offerStillOpen = session.IsInteracting;
        int pending = CampaignFixture.Read(session, quest);
        CampaignFixture.Keys(session, "\rTS");
        string[] already = [.. session.TurnMessages];
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.West);
        InteriorDataFixture.MoveTo(session, InteriorDataFixture.At(41 + landmarkIndex));
        var landmark = session.Enter();
        CampaignFixture.Keys(session, " ");
        int done = CampaignFixture.Read(session, quest);
        InteriorDataFixture.MoveTo(session, InteriorDataFixture.At(location));
        _ = EnterCastle(session);
        _ = session.Move(OutDirection.East);
        CampaignFixture.Keys(session, "T ");

        // Assert.
        wrongTile.ShouldBe([OutText.NotHere]);
        offerStillOpen.ShouldBeTrue();
        pending.ShouldBe(-1);
        already.ShouldContain(OutText.ForMeAlready);
        landmark.ShouldBeOfType<OutEnterResult.Landmark>();
        done.ShouldBe(1);
        CampaignFixture.Read(session, quest).ShouldBe(0);
        CampaignFixture.Read(session, quest + 2).ShouldBe(0);
        CampaignFixture.Read(session, 0x1c).ShouldBe(10);
        CampaignFixture.Read(session, 0x18).ShouldBe(21);
    }

    [Fact]
    public void Interact_GivenTheJesterWasKilledAndTheGuardsAreAlerted_ShouldNotReportTheCompletedQuest()
    {
        // Arrange.
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(33));
        CampaignFixture.Word(player, Quest1, 1);
        var session = CampaignFixture.Start(player, CampaignFixture.Layout(33));
        _ = EnterCastle(session);
        InteriorDataFixture.Actor(session, 0, 0x13, 0, 8);

        // Act.
        _ = session.BeginAttack(OutDirection.North);
        _ = session.Move(OutDirection.East);
        CampaignFixture.Keys(session, "T");

        // Assert.
        session.InteractionText.ShouldBe(OutText.TransactKing);
        session.TurnMessages.ShouldBe([OutText.Rejects]);
        session.IsInteracting.ShouldBeFalse();
        CampaignFixture.Read(session, Quest1).ShouldBe(1);
        CampaignFixture.Read(session, 0x18).ShouldBe(10);
    }

    [Fact]
    public void Interact_GivenTheKingIsPaidInPence_ShouldUseCopperAndAnIntegerHitPointReward()
    {
        // Arrange.
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(33));
        CampaignFixture.Word(player, 0x24, 10);
        CampaignFixture.Word(player, 0x38, 1);
        var session = CampaignFixture.Start(player, CampaignFixture.Layout(33));

        // Act.
        _ = EnterCastle(session);
        _ = session.Move(OutDirection.East);
        session.TakeSounds();
        CampaignFixture.Keys(session, "TP11\r");
        string[] refused = [.. session.TurnMessages];
        int[] refusedSounds = [.. session.TakeSounds()];
        CampaignFixture.Keys(session, "TP3\r");
        string[] paid = [.. session.TurnMessages];

        // Assert. 794e: DS:15a5, DS:15bb and "pence" (DS:15d0), the amount after DS:15d6, DS:15e1 and "thee <n> hit points".
        paid.ShouldBe(
        [
            OutText.OfferFirst,
            OutText.OfferSecond + OutText.PenceWord,
            OutText.HowMuch + "3",
            OutText.InReturn,
            OutText.ThereHit + "4" + OutText.HitPoints
        ]);
        refused.ShouldContain(OutText.NotThatMuch);
        refusedSounds.ShouldBe([1]); // 794e: sound 1 with DS:03e4.
        session.Coins.ShouldBe(7);
        session.HitPoints.ShouldBe(154);
        session.Turns.ShouldBe(4u);
        CampaignFixture.Read(session, Quest1).ShouldBe(0);
    }

    [Fact]
    public void Interact_GivenTheKingQuestRequestAndReward_ShouldPlaceTheDosTextsAtTheirCells()
    {
        // Arrange. Castle 1 sends the player to a landmark and pays in strength (7526, 78af, 769d).
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(33));
        CampaignFixture.Word(player, 0x38, 1);
        var session = CampaignFixture.Start(player, CampaignFixture.Layout(33));
        _ = EnterCastle(session);
        _ = session.Move(OutDirection.East);

        // Act.
        CampaignFixture.Keys(session, "TS");
        var request = session.InteractionCells.ToArray();
        string requestPrompt = session.InteractionText;
        var requestCursor = session.CursorCell;
        string[] lines = [.. session.TurnMessages];
        bool framed = session.InteractionFramesBox; // Read before Space completes the box.
        CampaignFixture.Keys(session, " ");
        int pending = CampaignFixture.Read(session, Quest1);
        CampaignFixture.Word(player, Quest1, 1);
        var rewarded = CampaignFixture.Start(player, CampaignFixture.Layout(33));
        _ = EnterCastle(rewarded);
        _ = rewarded.Move(OutDirection.East);
        CampaignFixture.Keys(rewarded, "T");
        var reward = rewarded.InteractionCells.ToArray();

        // Assert.
        lines.ShouldBe([OutText.OfferFirst, OutText.OfferSecond]);
        framed.ShouldBeTrue(); // 7526 calls 21c2: the framed clear.
        requestPrompt.ShouldBe(OutText.ContinuePrompt); // ab39: DS:19d2 at column 1, row 24.
        requestCursor.ShouldBe((1 + OutText.ContinuePrompt.Length, 24));
        pending.ShouldBe(-1);
        request.Length.ShouldBe(4);
        request[0].ShouldBe(new OutTextCell(0xb, 6, OutText.FindFirst, OutTextColor.Normal));
        request[2].ShouldBe(new OutTextCell(0xb, 10, OutText.QuestSecond, OutTextColor.Normal));
        request[3].ShouldBe(new OutTextCell(0xb, 0xb, OutText.QuestThird, OutTextColor.Normal));
        reward.Length.ShouldBe(4);
        reward[0].Text.ShouldStartWith(OutText.AhPrefix);
        reward[0].Text.ShouldEndWith(OutText.QuestDone);
        reward[1].ShouldBe(new OutTextCell(10, 6, OutText.QuestDoneSecond, OutTextColor.Normal));
        reward[2].ShouldBe(new OutTextCell(8, 8, OutText.ForThisGive, OutTextColor.Normal));
        reward[3].Column.ShouldBe(10);
        reward[3].Row.ShouldBe(9);
        reward[3].Text.ShouldContain(OutText.PointWord);
        reward[3].Text.ShouldEndWith(OutText.OfStrength);
    }

    [Fact]
    public void Interact_GivenACastleAwayFromALock_ShouldPrintUnlockWhatAndRequestSoundOne()
    {
        // Arrange. 7c31: DS:0ce3 with sound 1 unless the cell below the player is a west or east lock.
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(33));
        CampaignFixture.Word(player, 0x38, 1);
        var session = CampaignFixture.Start(player, CampaignFixture.Layout(33));
        _ = EnterCastle(session);
        session.TakeSounds();

        // Act.
        CampaignFixture.Keys(session, "U");

        // Assert.
        session.InteractionText.ShouldBe(OutText.UnlockWord + OutText.UnlockWhat);
        session.TakeSounds().ShouldBe([1]);
    }

    [Theory]
    [InlineData(2, 9, 3, 0)]
    [InlineData(4, 14, 5, 1)]
    [InlineData(6, 19, 7, 2)]
    [InlineData(8, 24, 9, 3)]
    public void Interact_GivenAnEvenCastleRawKillAndReturn_ShouldAwardOneGemAndClearTheQuest(
        int castle,
        int rawType,
        int floor,
        int gem)
    {
        // Arrange.
        int location = 32 + castle;
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(location));
        CampaignFixture.Word(player, FirstGem + 2 * gem, 1);
        CampaignFixture.Word(player, 0x38, 1);
        var session = CampaignFixture.Start(player, CampaignFixture.Layout(location));
        (int Type, int Coins, int Experience)? notified = null;
        session.DungeonMonsterKilled += type => notified = (type, session.Coins, session.Experience);

        // Act.
        _ = EnterCastle(session);
        _ = session.Move(OutDirection.East);
        CampaignFixture.Keys(session, "TS ");
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.West);
        InteriorDataFixture.MoveTo(session, InteriorDataFixture.At(49));
        _ = session.Enter();
        DungeonRun run = session.ActiveDungeon.ShouldNotBeNull();
        for (int level = 1; level < floor; level++)
        {
            SetLadder(run, DungeonCell.LadderDown);
            _ = session.NavigateDungeon(DungeonCommand.Climb);
        }

        // Inject well-formed raw encounters at the relevant depth, not alternate quest rules.
        var other = KillAhead(session, run, rawType - 1);
        int beforeTarget = CampaignFixture.Read(session, 0x3a + 2 * castle);
        int coins = session.Coins;
        int experience = session.Experience;
        session.TakeSounds();
        var kill = KillAhead(session, run, rawType);
        var killMessages = session.TurnMessages.ToArray();
        int[] killSounds = [.. session.TakeSounds()];
        for (int level = floor; level > 0; level--)
        {
            SetLadder(run, DungeonCell.LadderUp);
            _ = session.NavigateDungeon(DungeonCommand.Climb);
        }

        InteriorDataFixture.MoveTo(session, InteriorDataFixture.At(location));
        _ = EnterCastle(session);
        _ = session.Move(OutDirection.East);
        CampaignFixture.Keys(session, "T");
        bool waiting = session.IsAnimating;
        string promptWhileWaiting = session.MessageRows[3];
        var cursorWhileWaiting = session.CursorCell;
        bool refused = !session.Interact(' ');
        int waited = 0;
        while (session.IsAnimating)
        {
            _ = session.AdvanceDosTimerTick();
            waited++;
        }

        string promptAfterWaiting = session.MessageRows[3];
        CampaignFixture.Keys(session, " ");
        int afterReport = CampaignFixture.Read(session, 0x3a + 2 * castle);
        int beforeGet = session.Food;
        _ = session.Move(OutDirection.East);
        CampaignFixture.Keys(session, "GGGGGGGGG");
        int afterNine = session.Food;
        CampaignFixture.Keys(session, "G");

        // Assert.
        other.ShouldBe(DungeonCommandResult.Killed);
        beforeTarget.ShouldBe(-1);
        kill.ShouldBe(DungeonCommandResult.Killed);
        notified.ShouldBe((rawType, coins, experience));
        killMessages.ShouldContain(OutText.CompletedQuest);
        killSounds.Take(3).ShouldBe([7, 2, 5]); // Swing (0c52), weapon hit (0953), then quest done (5085).
        afterReport.ShouldBe(0);
        waiting.ShouldBeTrue(); // 7738: ac2b(10) before ab39 prints its prompt; the key waits in the BIOS buffer.
        promptWhileWaiting.ShouldBeEmpty();
        cursorWhileWaiting.ShouldBeNull();
        refused.ShouldBeTrue();
        waited.ShouldBe(10);
        promptAfterWaiting.ShouldBe(OutText.ContinuePrompt);
        CampaignFixture.Read(session, FirstGem + 2 * gem).ShouldBe(2);
        Enumerable.Range(0, 4).Where(index => index != gem)
            .Select(index => CampaignFixture.Read(session, FirstGem + 2 * index)).ShouldAllBe(count => count == 0);
        if (gem == 3)
        {
            (session.Food - beforeGet).ShouldBeInRange(18, 279);
        }
        else
        {
            session.Food.ShouldBe(beforeGet);
        }

        session.InteractionText.ShouldBe(OutText.GetWord);
        session.TurnMessages.Take(2).ShouldBe([OutText.NoPermission, OutText.PermissionSuffix]); // 5469.
        session.Food.ShouldBe(afterNine);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(-1)]
    public void Interact_GivenTheTimeMachineIsBoarded_ShouldCheckFourNonzeroWordsAfterBoarding(int missing)
    {
        // Arrange.
        byte[] player = CampaignFixture.Player(39, 39);
        for (int gem = 0; gem < 4; gem++)
        {
            CampaignFixture.Word(player, FirstGem + 2 * gem, gem == missing ? 0 : -1);
        }

        CampaignFixture.Word(player, 0xaa, 1);
        CampaignFixture.Word(player, 0xc4, 18);
        CampaignFixture.Word(player, 0xc6, 2);
        CampaignFixture.Word(player, 0xc8, 39);
        CampaignFixture.Word(player, 0xca, 39);
        var session = CampaignFixture.Start(player);

        // Act.
        CampaignFixture.Keys(session, "B");
        var transfer = session.PendingMondainDeparture;
        var boarded = session.CaptureTransfer();
        bool awaitingKey = session.IsInteracting;
        string[] prompt = session.InteractionCells.Select(cell => cell.Text).ToArray();
        bool pollCompleted = session.PollWithoutKey();
        uint beforeKey = session.Turns;
        bool acknowledged = session.Interact(' ');
        uint afterKey = session.Turns;
        bool promptClosed = !session.IsInteracting;
        int afterKeyVehicle = CampaignFixture.Read(session, 0x30);
        int afterKeyObjects = CampaignFixture.Read(session, 0xaa);
        bool dispatched = session.Interact('X');

        // Assert.
        CampaignFixture.Read(boarded.Record, 0x30).ShouldBe(7);
        CampaignFixture.Read(boarded.Record, 0xb4).ShouldBe(18);
        CampaignFixture.Read(boarded.Record, 0xaa).ShouldBe(0);
        session.PendingSpaceDeparture.ShouldBeNull();
        pollCompleted.ShouldBeFalse();
        beforeKey.ShouldBe(0u);
        promptClosed.ShouldBeTrue();
        afterKeyVehicle.ShouldBe(7);
        afterKeyObjects.ShouldBe(0);
        if (missing < 0)
        {
            transfer.ShouldNotBeNull().Record.Bytes.ToArray().ShouldBe(boarded.Record.Bytes.ToArray());
            awaitingKey.ShouldBeFalse();
            acknowledged.ShouldBeFalse();
            dispatched.ShouldBeFalse();
            afterKey.ShouldBe(0u);
        }
        else
        {
            transfer.ShouldBeNull();
            awaitingKey.ShouldBeTrue();
            prompt.ShouldBe([OutText.TimeMachineFirst, OutText.TimeMachineSecond, OutText.TimeMachineThird]);
            acknowledged.ShouldBeTrue();
            afterKey.ShouldBe(1u);
            dispatched.ShouldBeTrue();
            session.Turns.ShouldBe(2u);
            CampaignFixture.Read(session, 0x30).ShouldBe(0);
            CampaignFixture.Read(session, 0xc4).ShouldBe(18);
        }
    }

    [Fact]
    public void Interact_GivenTheKeyFitsTheEmptyWestCell_ShouldNotRescueAndLoseTheKeyOnReentry()
    {
        // Arrange.
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(33));
        CampaignFixture.Word(player, 0x32, PlayerRecordFixture.Seed + 8);
        var session = CampaignFixture.Start(player, Jail());

        // Act.
        EnterJail(session);
        _ = session.BeginAttack(OutDirection.North);
        Walk(session, OutDirection.South, 6);
        Walk(session, OutDirection.East, 31);
        CampaignFixture.Keys(session, "U");
        var enteredEmptyCell = session.Move(OutDirection.North);
        _ = session.Move(OutDirection.South);
        Walk(session, OutDirection.East, 4);
        CampaignFixture.Keys(session, "U");
        string[] wrong = [.. session.TurnMessages];
        Walk(session, OutDirection.West, 36);
        bool rescued = session.IsInteracting;
        EnterJail(session);
        Walk(session, OutDirection.South, 6);
        Walk(session, OutDirection.East, 31);
        CampaignFixture.Keys(session, "U");
        string[] noKey = [.. session.TurnMessages];
        var door = session.Move(OutDirection.North);

        // Assert.
        enteredEmptyCell.ShouldBe(OutMoveResult.Moved);
        wrong.ShouldBe([OutText.NotCorrect, OutText.CorrectKey]);
        rescued.ShouldBeFalse();
        session.Coins.ShouldBe(0);
        noKey.ShouldBe([OutText.NoKey]);
        door.ShouldBe(OutMoveResult.InteriorBlocked);
    }

    [Theory]
    [InlineData(33, 0x3c, QuestReward.Strength, 12, 1)]
    [InlineData(34, 0x3e, QuestReward.Gem, 0, 2)]
    public void Interact_GivenTheKingGivesAReward_ShouldRecordItAndSaveItWithTheSlot(int location, int questOffset, QuestReward reward,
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
        File.ReadAllBytes(PlayerSlotStorageTestsBase.RecordPath(storage, slot)).Length.ShouldBe(PlayerRecord.Size);
        BinaryPrimitives.ReadInt16LittleEndian(File.ReadAllBytes(PlayerSlotStorageTestsBase.RecordPath(storage, slot)).AsSpan(questOffset)).ShouldBe((short)0);
    }

    [Theory]
    [InlineData(Overworld, 'G', new[] { OutText.GetWord, OutText.Query })]
    [InlineData(CommandZoneFixture.Town, 'G', new[] { OutText.GetWord, OutText.GetWhat, OutText.Query })]
    [InlineData(Dungeon, 'G', new[] { OutText.GetWord, OutText.Query })]
    [InlineData(Overworld, 'H', new[] { OutText.HyperJump })]
    [InlineData(CommandZoneFixture.Town, 'H', new[] { OutText.HyperJump })]
    [InlineData(Dungeon, 'H', new[] { OutText.HyperJump })]
    [InlineData(Overworld, 'V', new[] { OutText.ViewQuery })]
    [InlineData(CommandZoneFixture.Town, 'V', new[] { OutText.ViewQuery })]
    [InlineData(Dungeon, 'V', new[] { OutText.ViewQuery })]
    [InlineData(Overworld, 'K', new[] { OutText.KLimb, OutText.Query })]
    [InlineData(CommandZoneFixture.Town, 'K', new[] { OutText.KLimb, OutText.Query })]
    [InlineData(Overworld, 'O', new[] { OutText.OpenWord, OutText.Query })]
    [InlineData(CommandZoneFixture.Town, 'O', new[] { OutText.OpenWord, OutText.Query })]
    [InlineData(Overworld, 'U', new[] { OutText.UnlockWord, OutText.Query })]
    [InlineData(CommandZoneFixture.Town, 'U', new[] { OutText.UnlockWord, OutText.UnlockWhat })]
    [InlineData(Overworld, 'X', new[] { OutText.XitWhat })]
    [InlineData(CommandZoneFixture.Town, 'X', new[] { OutText.XitQuery })]
    [InlineData(Dungeon, 'X', new[] { OutText.XitQuery })]
    [InlineData(Overworld, 'B', new[] { OutText.NothingToBoard })]
    [InlineData(CommandZoneFixture.Town, 'B', new[] { OutText.BoardQuery })]
    [InlineData(Dungeon, 'B', new[] { OutText.BoardQuery })]
    [InlineData(Overworld, 'T', new[] { OutText.TransactQuery })]
    [InlineData(Dungeon, 'T', new[] { OutText.TransactQuery })]
    public void Interact_GivenARefusedCommand_ShouldPrintTheDosLinePlaySoundOneAndTakeATurn(int zone, char key, string[] expected)
    {
        // Arrange.
        var session = CommandZoneFixture.Start(zone);
        uint turns = session.Turns;
        session.TakeSounds();

        // Act.
        bool dispatched = session.Interact(key);

        // Assert.
        dispatched.ShouldBeTrue();
        session.InteractionText.ShouldBe(string.Concat(expected));
        session.TakeSounds().ShouldContain(1);
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Interact_GivenTransactAwayFromACounter_ShouldPrintTheCounterLineOnItsOwnRowWithSoundOne()
    {
        // Arrange. 7377: "Transact", then DS:128a on the next line, then sound 1.
        var session = CommandZoneFixture.Start(CommandZoneFixture.Town);
        session.TakeSounds();

        // Act.
        session.Interact('T');

        // Assert.
        session.InteractionText.ShouldBe(OutText.TransactWord);
        session.TurnMessages.ShouldBe([OutText.NotByCounter]);
        session.TakeSounds().ShouldBe([1]);
    }

    [Theory]
    [InlineData(Overworld, 'K')]
    [InlineData(Overworld, 'O')]
    [InlineData(Overworld, 'U')]
    [InlineData(CommandZoneFixture.Town, 'K')]
    public void Interact_GivenALowercaseRefusedCommand_ShouldBeDispatchedToo(int zone, char key)
    {
        // Arrange.
        var session = CommandZoneFixture.Start(zone);

        // Act.
        bool dispatched = session.Interact(char.ToLowerInvariant(key));

        // Assert.
        dispatched.ShouldBeTrue();
    }

    [Theory]
    [InlineData('I')]
    [InlineData('K')]
    [InlineData('O')]
    [InlineData('U')]
    public void Interact_GivenDungeonKeys_ShouldLeaveThemToTheDungeonDispatcher(char key)
    {
        // Arrange.
        var session = CommandZoneFixture.Start(Dungeon);

        // Act.
        bool dispatched = session.Interact(key);

        // Assert.
        dispatched.ShouldBeFalse();
    }

    [Theory]
    [InlineData(CommandZoneFixture.Grass, new[] { OutText.InLands, "of Lord British" })]
    [InlineData(Water, new[] { OutText.AtSea })]
    [InlineData(Woods, new[] { OutText.InWoods })]
    public void Interact_GivenInformOnTheOverworld_ShouldNameTheTerrainAndContinent(byte fill, string[] expected)
    {
        // Arrange.
        var session = CommandZoneFixture.Start(Overworld, fill);
        uint turns = session.Turns;
        session.TakeSounds();

        // Act.
        session.Interact('I');

        // Assert.
        session.InteractionText.ShouldBe(OutText.Inform);
        session.TurnMessages.ShouldBe(expected);
        session.TakeSounds().ShouldBeEmpty();
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Interact_GivenInformInsideATown_ShouldNameTheCity()
    {
        // Arrange.
        var session = CommandZoneFixture.Start(CommandZoneFixture.Town);

        // Act.
        session.Interact('I');

        // Assert.
        session.TurnMessages.ShouldBe([OutText.CityOfLower + "Arnold"]);
    }

    [Fact]
    public void Interact_GivenInformOnADungeonEntrance_ShouldNameItWithoutThePrefix()
    {
        // Arrange. The player stands on location 49 without having entered it.
        var session = CommandZoneFixture.Start(Dungeon, enter: false);

        // Act.
        session.Interact('I');

        // Assert.
        session.TurnMessages.ShouldBe(["The Unholy Hole"]);
    }

    [Fact]
    public void Interact_GivenXitInAShuttle_ShouldParkItLikeAnyOtherVehicle()
    {
        // Arrange. 7d6b has no shuttle case.
        byte[] player = InteriorDataFixture.Player(49, 40);
        CommandZoneFixture.Word(player, 0x30, 6);
        CommandZoneFixture.Word(player, 0x38, 1);
        var session = CommandZoneFixture.Start(Overworld, player: player);

        // Act.
        session.Interact('X');

        // Assert.
        session.InteractionText.ShouldBe(OutText.XitWord);
        BinaryPrimitives.ReadUInt16LittleEndian(session.CaptureTransfer().Record.Bytes[0x30..]).ShouldBe((ushort)0);
    }

    [Fact]
    public void Interact_GivenDropOutdoors_ShouldPrintTheDropQuestionWithSoundOneAndTakeATurn()
    {
        // Arrange.
        byte[] record = InteriorDataFixture.Player(TownPoint.X, TownPoint.Y);
        DropFixture.Word(record, 0x38, 1);
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 2), DropFixture.Files(record, InteriorDataFixture.Layouts()), DungeonDataFixture.Clock);
        session.TakeSounds();
        uint turns = session.Turns;

        // Act.
        session.Interact('D').ShouldBeTrue();

        // Assert.
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldBe(OutText.DropQuery);
        session.TakeSounds().ShouldBe([1]);
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Interact_GivenDropInTown_ShouldAskForPenceWeaponOrArmour()
    {
        // Arrange.
        var session = StartTown(0x04);

        // Act.
        DropFixture.Keys(session, "d");

        // Assert.
        session.IsInteracting.ShouldBeTrue();
        session.InteractionText.ShouldBe(OutText.DropPrompt);
    }

    [Fact]
    public void Interact_GivenDropWithAnUnknownChoice_ShouldPrintNone()
    {
        // Arrange.
        var session = StartTown(0x04);

        // Act.
        DropFixture.Keys(session, "DX");

        // Assert.
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldBe(DropLine(OutText.NoneLower));
    }

    [Fact]
    public void Interact_GivenDropPenceOfZero_ShouldPrintNone()
    {
        // Arrange.
        var session = StartTown(0x33, coins: 50);

        // Act.
        DropFixture.Keys(session, "DP");
        string prompt = session.InteractionText;
        DropFixture.Keys(session, "\r");

        // Assert.
        prompt.ShouldBe(DropLine(OutText.PencePrompt));
        session.InteractionText.ShouldBe(DropLine(OutText.PencePrompt, OutText.NoneWord));
        DropFixture.Read(session, DropFixture.Coins).ShouldBe(50);
    }

    [Fact]
    public void Interact_GivenDropPenceMoreThanOwned_ShouldRefuseWithSoundOneAndKeepTheCoins()
    {
        // Arrange.
        var session = StartTown(0x33, coins: 50);
        session.TakeSounds();

        // Act.
        DropFixture.Keys(session, "DP51\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutText.NotThatMuch]);
        DropFixture.Read(session, DropFixture.Coins).ShouldBe(50);
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Interact_GivenDropPenceInATownOffTileThree_ShouldPrintOkButStillPayTheCoins()
    {
        // Arrange.
        var session = StartTown(0x04, coins: 50);
        session.TakeSounds();
        int hits = DropFixture.Read(session, DropFixture.Hits);

        // Act.
        DropFixture.Keys(session, "DP20\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutText.DropOk]);
        DropFixture.Read(session, DropFixture.Coins).ShouldBe(30);
        DropFixture.Read(session, DropFixture.Hits).ShouldBe(hits);
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Interact_GivenDropPenceInATownOnTileThree_ShouldGiveOneAndAHalfHitPointsPerPenceThenMaybeASpell()
    {
        // Arrange. A fixed clock gives a fixed seed; vary it to see both outcomes of the 16/255 draw.
        var outcomes = new HashSet<string>();
        for (int step = 0; step < 300 && outcomes.Count < 2; step++)
        {
            var session = StartTown(0x33, coins: 100, clock: new DropFixture.FixedClock(step));
            session.TakeSounds();
            int hits = DropFixture.Read(session, DropFixture.Hits);
            int spells = Enumerable.Range(0, 11).Sum(index => DropFixture.Read(session, Spells + 2 * index));

            // Act.
            DropFixture.Keys(session, "DP10\r");

            // Assert.
            DropFixture.Read(session, DropFixture.Hits).ShouldBe(hits + 15);
            DropFixture.Read(session, DropFixture.Coins).ShouldBe(90);
            session.TakeSounds().ShouldBe([5]);
            string message = session.TurnMessages.Single();
            int gained = Enumerable.Range(0, 11).Sum(index => DropFixture.Read(session, Spells + 2 * index)) - spells;
            (message, gained).ShouldBeOneOf((OutText.DropShazam, 0), (OutText.Alakazot, 1));
            if (gained == 1)
            {
                // Spell 3 becomes 4, and the word written sits one entry past the table index (DS:3afa + 2 * spell).
                DropFixture.Read(session, Spells + 2 * 4).ShouldBe(0);
                DropFixture.Read(session, Spells + 2 * 1).ShouldBe(0);
            }

            outcomes.Add(message);
        }

        outcomes.ShouldBe([OutText.DropShazam, OutText.Alakazot], ignoreOrder: true);
    }

    [Fact]
    public void Interact_GivenDropPenceInATownOnTileThree_ShouldDrawTheSpellChanceBeforeTheSpell()
    {
        // Arrange. Run many seeds and record what the command did; the draws before it are unknown, so look for
        // the single skip count at which "chance, then spell" explains every run.
        var runs = new List<(DropFixture.FixedClock Clock, int Spell)>();
        for (int step = 0; step < 400; step++)
        {
            var clock = new DropFixture.FixedClock(step);
            var session = StartTown(0x33, coins: 100, clock: clock);

            // Act.
            DropFixture.Keys(session, "DP10\r");

            // Assert. A granted spell raises one word by one, one entry past the table index (DS:3afa + 2 * spell).
            int granted = Enumerable.Range(0, 11).SingleOrDefault(index => index > 0 && DropFixture.Read(session, Spells + 2 * index) == 1);
            session.TurnMessages.ShouldBe([granted == 0 ? OutText.DropShazam : OutText.Alakazot]);
            runs.Add((clock, granted));
        }

        int[] skips =
        [
            .. Enumerable.Range(0, 300).Where(skipped => runs.All(run =>
            {
                var expected = Replay(run.Clock, skipped);
                if (expected.Next(1, 255) >= 17)
                {
                    return run.Spell == 0;
                }

                int spell = expected.Next(1, 7);
                return run.Spell == (spell == 3 ? 4 : spell) + 1;
            }))
        ];
        runs.Count(run => run.Spell != 0).ShouldBeGreaterThan(5);
        skips.ShouldNotBeEmpty();
    }

    [Fact]
    public void Interact_GivenDropPenceInACastleOffTheTiles_ShouldPrintOkWithoutSound()
    {
        // Arrange.
        var session = StartCastle(0x04, coins: 50);
        session.TakeSounds();

        // Act.
        DropFixture.Keys(session, "DP20\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutText.DropOk]);
        DropFixture.Read(session, DropFixture.Coins).ShouldBe(30);
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Interact_GivenDropPenceOnCastleTileFive_ShouldAddThreeFoodPerPence()
    {
        // Arrange.
        var session = StartCastle(0x35, coins: 50);
        session.TakeSounds();
        int food = DropFixture.Read(session, Food);

        // Act.
        DropFixture.Keys(session, "DP7\r");

        // Assert.
        session.TurnMessages.ShouldBe([OutText.DropShazam]);
        DropFixture.Read(session, Food).ShouldBe(food + 21);
        session.TakeSounds().ShouldBe([5]);
    }

    [Fact]
    public void Interact_GivenDropPenceOnCastleTileFour_ShouldNeedTenPenceForARandomWeapon()
    {
        // Arrange.
        var small = StartCastle(0x34, coins: 50);
        var large = StartCastle(0x34, coins: 50);

        // Act.
        DropFixture.Keys(small, "DP9\r");
        DropFixture.Keys(large, "DP10\r");

        // Assert.
        small.TurnMessages.ShouldBe([OutText.DropShazam]);
        WeaponCount(small).ShouldBe(0);
        large.TurnMessages.ShouldBe([OutText.DropShazam]);
        WeaponCount(large).ShouldBe(1);
    }

    [Fact]
    public void Interact_GivenDropPenceOnCastleTileThree_ShouldRaiseOneRandomAttributeByPenceOverTenCappedAtNinetyNine()
    {
        // Arrange.
        int skipped = PreCommandDraws();
        for (int step = 0; step < 12; step++)
        {
            var clock = new DropFixture.FixedClock(step);
            var session = StartCastle(0x33, coins: 500, clock: clock, attributes: 95);
            int selector = Replay(clock, skipped).Next(1, 6);

            // Act.
            DropFixture.Keys(session, "DP100\r");

            // Assert. Only the drawn word moves, +10 capped at 99.
            for (int index = 1; index <= 6; index++)
            {
                DropFixture.Read(session, DropFixture.Hits + 2 * index).ShouldBe(index == selector ? 99 : 95);
            }

            session.TurnMessages.ShouldBe([OutText.DropShazam]);
        }
    }

    [Fact]
    public void Interact_GivenDropWeapon_ShouldListTheOwnedWeaponsAndDecrementTheChosenOne()
    {
        // Arrange.
        var session = StartTown(0x04, patch: record =>
        {
            DropFixture.Word(record, DropFixture.Weapons + 2 * 2, 3);
            DropFixture.Word(record, DropFixture.Weapons + 2 * 5, 1);
        });

        // Act.
        DropFixture.Keys(session, "DW");
        string prompt = session.InteractionText;
        string[] lines = [.. session.InteractionLines];
        DropFixture.Keys(session, "C");

        // Assert.
        prompt.ShouldBe(DropLine(OutText.WeaponPrompt));
        lines.Length.ShouldBe(2);
        lines[0].ShouldStartWith("c" + OutText.ListParen);
        lines[1].ShouldStartWith("f" + OutText.ListParen);
        DropFixture.Read(session, DropFixture.Weapons + 2 * 2).ShouldBe(2);
        DropFixture.Read(session, DropFixture.Weapons + 2 * 5).ShouldBe(1);
        session.IsInteracting.ShouldBeFalse();
    }

    [Fact]
    public void Interact_GivenDropWeaponOfTheLastReadiedWeapon_ShouldUnreadyItToHands()
    {
        // Arrange.
        var session = StartTown(0x04, patch: record =>
        {
            DropFixture.Word(record, DropFixture.Weapons + 2 * 2, 1);
            DropFixture.Word(record, ReadiedWeapon, 2);
        });

        // Act.
        DropFixture.Keys(session, "DWc");

        // Assert.
        DropFixture.Read(session, DropFixture.Weapons + 2 * 2).ShouldBe(0);
        DropFixture.Read(session, ReadiedWeapon).ShouldBe(0);
    }

    [Fact]
    public void Interact_GivenDropWeaponThatIsNotTheReadiedOne_ShouldKeepTheReadiedWeapon()
    {
        // Arrange.
        var session = StartTown(0x04, patch: record =>
        {
            DropFixture.Word(record, DropFixture.Weapons + 2 * 2, 1);
            DropFixture.Word(record, DropFixture.Weapons + 2 * 3, 1);
            DropFixture.Word(record, ReadiedWeapon, 3);
        });

        // Act.
        DropFixture.Keys(session, "DWc");

        // Assert.
        DropFixture.Read(session, ReadiedWeapon).ShouldBe(3);
    }

    [Fact]
    public void Interact_GivenDropWeaponWithNoneOwnedOrABadKey_ShouldPrintNone()
    {
        // Arrange.
        var empty = StartTown(0x04);
        var owned = StartTown(0x04, patch: record => DropFixture.Word(record, DropFixture.Weapons + 2 * 2, 1));

        // Act.
        DropFixture.Keys(empty, "DW");
        DropFixture.Keys(owned, "DWd");

        // Assert. Hands (index 0) are never listed, and DOS lowercases the reply before subtracting 'a'.
        empty.IsInteracting.ShouldBeFalse();
        empty.InteractionText.ShouldBe(DropLine(OutText.WeaponPrompt, OutText.NoneWord));
        owned.InteractionText.ShouldBe(DropLine(OutText.WeaponPrompt, OutText.NoneWord));
        DropFixture.Read(owned, DropFixture.Weapons + 2 * 2).ShouldBe(1);
    }

    [Fact]
    public void Interact_GivenDropArmourOfTheReadiedLastItem_ShouldUnreadyItAndAcceptAnUppercaseKey()
    {
        // Arrange.
        var session = StartCastle(0x04, patch: record =>
        {
            DropFixture.Word(record, DropFixture.Armours + 2 * 3, 1);
            DropFixture.Word(record, ReadiedArmour, 3);
        });

        // Act.
        DropFixture.Keys(session, "DA");
        string[] lines = [.. session.InteractionLines];
        string prompt = session.InteractionText;
        DropFixture.Keys(session, "D");

        // Assert.
        prompt.ShouldBe(DropLine(OutText.ArmourPrompt));
        lines.Length.ShouldBe(1);
        lines[0].ShouldStartWith("d" + OutText.ListParen);
        DropFixture.Read(session, DropFixture.Armours + 2 * 3).ShouldBe(0);
        DropFixture.Read(session, ReadiedArmour).ShouldBe(0);
    }

    [Fact]
    public void Interact_GivenDropIsUsedOnce_ShouldTakeATurnPerCommand()
    {
        // Arrange.
        var session = StartTown(0x04, coins: 5);
        uint turns = session.Turns;

        // Act.
        DropFixture.Keys(session, "DP1\r");

        // Assert.
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Interact_GivenTheReadyCommand_ShouldTakePromptAndSelectionLinesFromTheExecutable()
    {
        // Arrange. bc20 prints DS:26a3; an unknown key prints "Ready " (its first six characters) and DS:26be.
        var session = OutOverworldFixture.Start();

        // Act.
        _ = session.Interact('R');
        string prompt = session.InteractionText;
        _ = session.Interact('X');

        // Assert.
        prompt.ShouldBe(OutText.ReadyPrompt);
        session.InteractionText.ShouldBe(OutText.ReadyPrompt[..6] + OutText.ReadyNothing);
    }

    [Theory]
    [InlineData('W', OutText.ReadyWeapon)]
    [InlineData('A', OutText.ReadyArmour)]
    [InlineData('S', OutText.ReadySpell)]
    public void Interact_GivenEachReadyCategoryKey_ShouldShowTheDosLabelAfterReady(char key, string label)
    {
        // Arrange. bb99, bbc6 and bbf3 print their label at column 7, after the "Ready " left by bc20.
        var session = OutOverworldFixture.Start();
        _ = session.Interact('R');

        // Act.
        _ = session.Interact(key);

        // Assert.
        session.InteractionText.ShouldBe(OutText.ReadyPrompt[..6] + label);
    }

    [Fact]
    public void Interact_GivenTheZtatsScreen_ShouldShowTheDosLinesAndLabels()
    {
        // Arrange. bfe6: " Inventory " title at (13,0), "Player: " and "A Level N" lines at column 2, rows 2 and 3.
        var record = Record();
        OutStatsFixture.Word(record, Experience, 2500);
        OutStatsFixture.Word(record, Sex, 1);
        OutStatsFixture.Word(record, Race, 2);
        OutStatsFixture.Word(record, OutStatsFixture.Class, 3);
        var session = OutStatsFixture.Start(record);

        // Act.
        _ = session.Interact('Z');
        var cells = session.InteractionCells;

        // Assert.
        session.InteractionText.ShouldBe(OutText.ContinuePrompt); // ab39 at the end of bfe6: DS:19d2 under the Ztats line.
        cells.ShouldContain(new OutTextCell(13, 0, "►", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(14, 0, " Inventory ", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(25, 0, "◄", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(2, 2, "Player: " + "QA Walker", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(
            2,
            3,
            "A Level " + "3" + " Female " + "Dwarf Thief",
            OutTextColor.Plain));
    }

    [Fact]
    public void Interact_GivenZtatsEntries_ShouldFillTwoThirteenRowColumnsWithDotLeadersAndDottedNumbers()
    {
        // Arrange. bee7: column 2 or 21 from row 5; be74 pads the name with dots to 13; bf22 prints four columns of dots.
        var record = Record();
        OutStatsFixture.Word(record, OutStatsFixture.Hits, 150);
        OutStatsFixture.Word(record, OutStatsFixture.Coins, 1234);
        OutStatsFixture.Word(record, Vessels, 7);
        var session = OutStatsFixture.Start(record);

        // Act.
        _ = session.Interact('Z');
        var entries = session.InteractionCells.Where(cell => cell.Row >= 5).ToArray();

        // Assert.
        entries[0].ShouldBe(new OutTextCell(
            2,
            5,
            Dotted("Hit Points", 150),
            OutTextColor.Normal));
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Copper pence.", 4)); // coins % 10
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Silver pieces", 3)); // tens digit
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Gold crowns..", 12)); // coins / 100
        entries.Select(cell => cell.Text).ShouldContain(Dotted("Enemy vessels", 7)); // 0xa6, "Enemy vessels"
    }

    [Fact]
    public void Interact_GivenMoreThanTwentySixZtatsEntries_ShouldBreakPagesAtTwentySixWithTheMoreMarker()
    {
        // Arrange. Seven attributes plus 20 owned weapons would exceed 26: own every weapon, armour and gem.
        var record = Record();
        for (int stat = 0; stat < 7; stat++)
        {
            OutStatsFixture.Word(record, OutStatsFixture.Hits + 2 * stat, 10 + stat);
        }

        for (int index = 1; index < 6; index++)
        {
            OutStatsFixture.Word(record, OutStatsFixture.Armours + 2 * index, 1);
        }

        for (int index = 1; index < 16; index++)
        {
            OutStatsFixture.Word(record, OutStatsFixture.Weapons + 2 * index, 1);
        }

        for (int gem = 0; gem < 4; gem++)
        {
            OutStatsFixture.Word(record, Gems + 2 * gem, 1);
        }

        var session = OutStatsFixture.Start(record);

        // Act.
        _ = session.Interact('Z');
        var first = session.InteractionCells.ToArray();
        string pageBreakPrompt = session.InteractionText;
        _ = session.Interact('x');
        bool stillOpen = session.IsInteracting;
        _ = session.Interact(' ');
        var second = session.InteractionCells.ToArray();
        _ = session.Interact('\r');

        // Assert.
        first.Count(cell => cell.Row >= 5 && cell.Row < 18).ShouldBe(26);
        first.ShouldContain(new OutTextCell(16, 19, "►", OutTextColor.Plain));
        pageBreakPrompt.ShouldBe(OutText.ContinuePrompt); // be9d calls ab39 as well.
        first.ShouldContain(new OutTextCell(17, 19, " More ", OutTextColor.Plain));
        first.Count(cell => cell.Column == 21).ShouldBe(13);
        stillOpen.ShouldBeTrue();
        second.Count(cell => cell.Row >= 5).ShouldBe(31 - 26); // 7 attributes, 5 armour, 15 weapons and 4 gems.
        second.ShouldNotContain(cell => cell.Row == 19);
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldBe("Ztats");
    }

    [Fact]
    public void Interact_GivenTheReadyMenu_ShouldDrawTheTitleAndCentreLowercaseLettersOnRowTen()
    {
        // Arrange. b9e2 draws " Ready " at (16,0); ba63 prints letter, DS:2686 and the name at column 15, row 10 - n/2 + k.
        var session = OutStatsFixture.Start(Record());
        _ = session.Interact('R');

        // Act.
        _ = session.Interact('W');
        var cells = session.InteractionCells;

        // Assert.
        cells.ShouldContain(new OutTextCell(17, 0, " Ready ", OutTextColor.Plain));
        cells.ShouldContain(new OutTextCell(15, 10, "a" + ") " + "Hands", OutTextColor.Normal));
    }

    [Theory]
    [InlineData(11, 1)]
    [InlineData(12, 2)]
    [InlineData(13, 3)]
    [InlineData(14, 4)]
    [InlineData(15, 4)]
    [InlineData(16, 5)]
    public void Interact_GivenBoardThenXit_ShouldUpdateTheRecordWithoutChangingOwnership(int tile, int vehicle)
    {
        // Arrange.
        var player = InteriorDataFixture.Player(49, 40);
        OutTradeFixture.Word(player, 0x96 + vehicle * 2, 1);
        OutTradeFixture.Word(player, ObjectOne, tile);
        OutTradeFixture.Word(player, ObjectOne + 2, 1);
        OutTradeFixture.Word(player, ObjectOne + 4, 49);
        OutTradeFixture.Word(player, ObjectOne + 6, 40);
        var session = OutTradeFixture.Start(player, GrassMap());

        // Act.
        bool board = session.Interact('b');
        byte[] boarded = session.CaptureTransfer().Record.Bytes.ToArray();
        bool xit = session.Interact('x');
        byte[] parked = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        board.ShouldBeTrue();
        xit.ShouldBeTrue();
        OutTradeFixture.Read(boarded, 0x30).ShouldBe(vehicle);
        OutTradeFixture.Read(boarded, ObjectZero).ShouldBe(tile);
        OutTradeFixture.Read(boarded, 0xaa).ShouldBe(0);
        OutTradeFixture.Read(boarded, ObjectOne + 2).ShouldBe(1); // Inactive bytes were not cleared.
        OutTradeFixture.Read(parked, 0x30).ShouldBe(0);
        OutTradeFixture.Read(parked, ObjectZero).ShouldBe(10);
        OutTradeFixture.Read(parked, ObjectZero + 2).ShouldBe(tile);
        OutTradeFixture.Read(parked, 0xaa).ShouldBe(1);
        OutTradeFixture.Read(parked, ObjectOne).ShouldBe(tile);
        OutTradeFixture.Read(parked, ObjectOne + 2).ShouldBe(tile);
        OutTradeFixture.Read(parked, ObjectOne + 4).ShouldBe(49);
        OutTradeFixture.Read(parked, ObjectOne + 6).ShouldBe(40);
        OutTradeFixture.Read(parked, 0x96 + vehicle * 2).ShouldBe(1);
    }

    [Theory]
    [InlineData(0x36, new[] { "           The Armour Shop of", "        Lord Eldric D'Charbonneux", "" })]
    [InlineData(0x3a, new[] { "           The Weapon Shop of", "        Lord Eldric D'Charbonneux", "" })]
    [InlineData(0x3c, new[] { "         Mad Chad's Magic Shoppe", "" })]
    [InlineData(0x38, new[] { "     Li'l Karelia's Finnish Grocery", "" })]
    [InlineData(0x3e, new[] { "          Scooter's Super Duper", "             Transport, Inc.", "" })]
    public void Interact_GivenAShopTransaction_ShouldShowTheShopNameBannerAboveTheList(int counter, string[] banner)
    {
        // Arrange. 2ff6, 30c0, 31b1, 3240 and 2f3b draw the name at row 4 (and 5) and return the row where the list starts.
        var player = InteriorDataFixture.Player(OutTradeFixture.Town);
        OutTradeFixture.Word(player, 0x24, 500);
        var session = OutTradeFixture.Start(
            player,
            GrassMap(),
            (byte)counter);
        _ = InteriorDataFixture.EnterEmpty(session);

        // Act.
        OutTradeFixture.Keys(session, "TB");
        var screen = session.InteractionLines;
        bool framed = session.InteractionFramesBox; // 2f3b to 32f8 call 21c2 before the banner.
        OutTradeFixture.Keys(session, " ");
        bool leftOver = session.IsInteracting;

        // Assert. The banner is part of the screen only while the transaction runs.
        screen.Take(banner.Length).ShouldBe(banner);
        framed.ShouldBeTrue();
        session.InteractionLines.ShouldBeEmpty();
        leftOver.ShouldBeFalse();
    }

    [Fact]
    public void Interact_GivenBuyingAtTheFoodShop_ShouldPlaceTheOfferTextsAndPrintTheLotsAtTheCursor()
    {
        // Arrange. 6de3 places DS:11da, DS:11f9 and DS:1213 under the banner and reads the lots at column 15.
        var player = InteriorDataFixture.Player(OutTradeFixture.Town);
        OutTradeFixture.Word(player, 0x24, 500);
        var session = OutTradeFixture.Start(player, GrassMap(), 0x38);
        _ = InteriorDataFixture.EnterEmpty(session);
        int food = session.Food;

        // Act.
        OutTradeFixture.Keys(session, "TB");
        string[] offer = [.. session.InteractionLines];
        OutTradeFixture.Keys(session, "3");
        string typing = session.InteractionText;
        OutTradeFixture.Keys(session, "\r");
        string[] window = [.. session.InteractionLines];
        bool clearsWindow = session.InteractionClearsWindow; // Read before Space completes the box.
        bool soldFramed = session.InteractionFramesBox;
        string line = session.InteractionText;
        OutTradeFixture.Keys(session, " ");

        // Assert. 5e6c clears the window and places DS:0da6 at column 18, row 9; "packs food" follows the lots.
        offer.ShouldContain(text => text.Contains(OutText.PacksCost, StringComparison.Ordinal)
            && text.Contains(OutText.Pence, StringComparison.Ordinal));
        offer.ShouldContain(text => text.EndsWith(OutText.EachHowMany, StringComparison.Ordinal));
        offer.ShouldContain(text => text.EndsWith(OutText.WishPurchase, StringComparison.Ordinal));
        typing.ShouldEndWith("3");
        window.Last().ShouldBe(new string(' ', 0x12) + OutText.SoldBang);
        clearsWindow.ShouldBeTrue(); // 5e6c clears only its window.
        soldFramed.ShouldBeTrue(); // The entry frame stays on the purchase box.
        window[0].Trim().Length.ShouldBeGreaterThan(0); // Screen() keeps the shop name at row 4, above the Sold! line.
        line.ShouldEndWith("3" + OutText.PacksFood);
        session.Food.ShouldBe(food + 30);
        session.IsInteracting.ShouldBeFalse();
    }

    [Fact]
    public void Interact_GivenSellingAtTheFoodShop_ShouldPrintTheUsedFoodRefusalThenNothing()
    {
        // Arrange. 6de3 places DS:11c3 at column 9 and prints DS:0220 at the cursor.
        var player = InteriorDataFixture.Player(OutTradeFixture.Town);
        var session = OutTradeFixture.Start(player, GrassMap(), 0x38);
        _ = InteriorDataFixture.EnterEmpty(session);

        // Act.
        OutTradeFixture.Keys(session, "TS");
        string[] window = [.. session.InteractionLines];
        bool clearsWindow = session.InteractionClearsWindow; // Read before Space completes the box.
        OutTradeFixture.Keys(session, " ");

        // Assert.
        window.ShouldContain(new string(' ', 9) + OutText.NoUsedFood);
        session.InteractionText.ShouldEndWith(OutText.NoneLower);
        clearsWindow.ShouldBeFalse(); // NoUsedFood is not a 5e4f box: the view is still cleared in full.
    }

    [Fact]
    public void Interact_GivenReadyAndStats_ShouldUseOwnedIndicesWithoutSpendingInventory()
    {
        // Arrange.
        byte[] player = InteriorDataFixture.Player(49, 40);
        OutTradeFixture.Word(player, 0xaa, 0);
        OutTradeFixture.Word(player, 0x62, 1);
        var session = OutTradeFixture.Start(player, GrassMap());

        // Act.
        OutTradeFixture.Keys(session, "rw");
        var available = session.InteractionCells.Select(cell => cell.Text).ToArray();
        uint pending = session.Turns;
        bool idle = session.PollWithoutKey();
        OutTradeFixture.Keys(session, "Bz");
        var stats = session.InteractionCells.Where(cell => cell.Color == OutTextColor.Readied).Select(cell => cell.Text).ToArray();
        var dagger = session.CaptureTransfer().Record.Bytes.ToArray();
        OutTradeFixture.Keys(session, " rwc");
        var unowned = session.CaptureTransfer().Record.Bytes.ToArray();
        OutTradeFixture.Keys(session, "RWA");
        var hands = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        pending.ShouldBe(PlayerRecordFixture.Turns);
        idle.ShouldBeFalse();
        available.TakeLast(2).ShouldBe(["a" + ") " + "Hands", "b" + ") " + "Dagger"]);
        stats.ShouldBe(["Dagger..........1"]); // DS:3a74 marks the readied entry; the name is padded to 13 and the value to 4 with dots.
        OutTradeFixture.Read(dagger, 0x2a).ShouldBe(1);
        OutTradeFixture.Read(unowned, 0x2a).ShouldBe(1);
        OutTradeFixture.Read(hands, 0x2a).ShouldBe(0);
        OutTradeFixture.Read(hands, 0x60).ShouldBe(-1);
        OutTradeFixture.Read(hands, 0x62).ShouldBe(1);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 4);
    }

    [Fact]
    public void Interact_GivenATransportPurchase_ShouldConsumeVisitTerrainAndParkAtTheFirstMatch()
    {
        // Arrange.
        var player = InteriorDataFixture.Player(OutTradeFixture.Town);
        OutTradeFixture.Word(player, 0x22, 25);
        OutTradeFixture.Word(player, 0x24, 500);
        OutTradeFixture.Word(player, 0xaa, 0);
        var map = GrassMap();
        map[(TownY - 1) * 84 + (TownX - 1) / 2] = 0x12; // Woods north-west of the town; odd X is the low nibble.
        var session = OutTradeFixture.Start(player, map, 0x3e);

        // Act.
        _ = InteriorDataFixture.EnterEmpty(session);
        OutTradeFixture.Keys(session, "TBA TBB ");
        var bought = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        OutTradeFixture.Read(bought, 0x24).ShouldBe(500 - 35 - 140);
        OutTradeFixture.Read(bought, 0x98).ShouldBe(1);
        OutTradeFixture.Read(bought, 0x9a).ShouldBe(1);
        OutTradeFixture.Read(bought, 0x30).ShouldBe(0);
        OutTradeFixture.Read(bought, 0xaa).ShouldBe(2);
        OutTradeFixture.Read(bought, ObjectOne).ShouldBe(11);
        OutTradeFixture.Read(bought, ObjectOne + 2).ShouldBe(2);
        OutTradeFixture.Read(bought, ObjectOne + 4).ShouldBe(TownX - 1);
        OutTradeFixture.Read(bought, ObjectOne + 6).ShouldBe(TownY - 1);
        OutTradeFixture.Read(bought, ObjectOne + 16).ShouldBe(12);
        OutTradeFixture.Read(bought, ObjectOne + 18).ShouldBe(1);
        OutTradeFixture.Read(bought, ObjectOne + 20).ShouldBe(TownX);
        OutTradeFixture.Read(bought, ObjectOne + 22).ShouldBe(TownY - 1);
    }

    [Fact]
    public void Interact_GivenAWeaponPurchaseThenSale_ShouldUseSharedInventoryAndUnreadySoldItem()
    {
        // Arrange.
        var player = InteriorDataFixture.Player(OutTradeFixture.Town);
        OutTradeFixture.Word(player, 0x1e, 24);
        OutTradeFixture.Word(player, 0x22, 25);
        OutTradeFixture.Word(player, 0x24, 500);
        OutTradeFixture.Word(player, 0xaa, 0);
        var session = OutTradeFixture.Start(player, GrassMap(), 0x3a);

        // Act.
        _ = InteriorDataFixture.EnterEmpty(session);
        OutTradeFixture.Keys(session, "TBC RWC");
        var bought = session.CaptureTransfer().Record.Bytes.ToArray();
        OutTradeFixture.Keys(session, "TSC ");
        var sold = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        OutTradeFixture.Read(bought, 0x24).ShouldBe(492);
        OutTradeFixture.Read(bought, 0x64).ShouldBe(1);
        OutTradeFixture.Read(bought, 0x2a).ShouldBe(2);
        OutTradeFixture.Read(sold, 0x24).ShouldBe(494);
        OutTradeFixture.Read(sold, 0x64).ShouldBe(0);
        OutTradeFixture.Read(sold, 0x2a).ShouldBe(0);
    }

    [Fact]
    public void Interact_GivenAWeaponPurchaseThenSale_ShouldPlaceSoldAndDoneAtColumnEighteenRowNine()
    {
        // Arrange. 5e6c places DS:0da6 and 5e88 places DS:0dac at column 18, row 9 of the cleared window.
        var player = InteriorDataFixture.Player(39, 39);
        OutTradeFixture.Word(player, 0x1e, 24);
        OutTradeFixture.Word(player, 0x22, 25);
        OutTradeFixture.Word(player, 0x24, 500);
        OutTradeFixture.Word(player, 0xaa, 0);
        var session = OutTradeFixture.Start(player, GrassMap(), 0x3a);
        _ = session.Enter();

        // Act.
        OutTradeFixture.Keys(session, "TBC");
        string[] sold = [.. session.InteractionLines];
        OutTradeFixture.Keys(session, " ");
        OutTradeFixture.Keys(session, "TSC");
        string[] done = [.. session.InteractionLines];

        // Assert.
        sold.Last().ShouldBe(new string(' ', 0x12) + OutText.SoldBang);
        done.Last().ShouldBe(new string(' ', 0x12) + OutText.DoneBang);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(15)]
    public void Interact_GivenAnArmourAndShuttleRoute_ShouldStopAtFundedSpaceDeparture(int parkedCount)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, parkedCount);
        var session = OutTradeFixture.Start(
            player,
            GrassMap(),
            0x36,
            northCounter: 0x3e);

        // Act.
        var entered = InteriorDataFixture.EnterEmpty(session);
        OutTradeFixture.Keys(session, "TBE RAE");
        var north = session.Move(OutDirection.North);
        OutTradeFixture.Keys(session, "TB");
        var offers = session.InteractionLines;
        OutTradeFixture.Keys(session, "F");
        byte[] beforeAcknowledgement = session.CaptureTransfer().Record.Bytes.ToArray();
        for (int i = 0; i < 30003; i++)
        {
            _ = session.AdvanceDosTimerTick();
        }

        bool stillWaiting = session.IsInteracting;
        OutTradeFixture.Keys(session, " ");
        byte[] purchased = session.CaptureTransfer().Record.Bytes.ToArray();
        _ = session.Move(OutDirection.South);
        var exited = session.Move(OutDirection.South);
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.North);
        uint boardingTurn = session.Turns;
        OutTradeFixture.Keys(session, "B");
        var departure = session.PendingSpaceDeparture.ShouldNotBeNull();
        var moveWhilePending = session.Move(OutDirection.East);
        bool tickWhilePending = session.AdvanceDosTimerTick();
        var saveWhilePending = session.Save();

        // Assert.
        entered.ShouldBeOfType<OutEnterResult.Entered>();
        north.ShouldBe(OutMoveResult.Moved);
        offers.Count(line => line.Contains("- ", StringComparison.Ordinal)).ShouldBe(parkedCount == 14 ? 1 : 4);
        // 7052: the letter at column 12, DS:0417 and the name, then DS:1183 and the price four wide at column 23.
        offers.ShouldContain(
            (new string(' ', 12) + "f" + OutText.ListParen + "Shuttle").PadRight(0x17)
            + "- " + "1260");
        stillWaiting.ShouldBeTrue();
        OutTradeFixture.Read(beforeAcknowledgement, 0x24).ShouldBe(668);
        OutTradeFixture.Read(beforeAcknowledgement, 0xa2).ShouldBe(0);
        OutTradeFixture.Read(beforeAcknowledgement, 0xb0).ShouldBe(123);
        OutTradeFixture.Read(beforeAcknowledgement, 0xb2).ShouldBe(456);
        OutTradeFixture.Read(purchased, 0xa2).ShouldBe(1);
        OutTradeFixture.Read(purchased, 0xaa).ShouldBe(parkedCount + 1);
        int parked = ObjectOne + parkedCount * 16;
        OutTradeFixture.Read(purchased, parked).ShouldBe(17);
        OutTradeFixture.Read(purchased, parked + 2).ShouldBe(1);
        OutTradeFixture.Read(purchased, parked + 4).ShouldBe(TownX - 1);
        OutTradeFixture.Read(purchased, parked + 6).ShouldBe(TownY - 1);
        exited.ShouldBe(OutMoveResult.ExitedInterior);
        AssertDeparture(departure, boardingTurn, parkedCount);
        moveWhilePending.ShouldBe(OutMoveResult.Unavailable);
        tickWhilePending.ShouldBeFalse();
        saveWhilePending.ShouldBe("OUT is suspended at the SPACE handoff.");
        session.Turns.ShouldBe(boardingTurn);
        session.InteractionText.ShouldBe(OutText.BoardWord + "Shuttle");
        // ac0a/add3 end the Board line at the departure, so it is on row 23 with its marker when SPACE starts (#139).
        session.MessageRows[2].ShouldBe(OutText.BoardWord + "Shuttle");
        session.Caps.ShouldContain(new OutCap(0, 23, true));
    }

    [Fact]
    public void Interact_GivenAnUnaffordableTransport_ShouldRequestSoundOneWithTheCannotAffordBox()
    {
        // Arrange. 5ea4 draws DS:0db2 and plays sound 1.
        byte[] player = ShuttleBuyer(3001, 1259, 0);
        OutTradeFixture.Word(player, 0x38, 1);
        byte[] map = GrassMap();
        Array.Fill(map, (byte)0x11);
        var session = OutTradeFixture.Start(player, map, 0x3e);
        _ = InteriorDataFixture.EnterEmpty(session);
        session.TakeSounds();

        // Act.
        OutTradeFixture.Keys(session, "TBF");
        string[] box = [.. session.InteractionLines];
        int[] sounds = [.. session.TakeSounds()];

        // Assert.
        sounds.ShouldBe([1]);
        box.Last().ShouldBe(new string(' ', 8) + OutText.NotAfford); // 5ea4: column 8, row 9.
        session.InteractionClearsWindow.ShouldBeTrue(); // 5ea4 clears only its window.
        session.InteractionFramesBox.ShouldBeTrue(); // The entry frame stays on the purchase box.
    }

    [Theory]
    [InlineData(2999, 2100, 0, 0x11, 'F', true)]
    [InlineData(3001, 1259, 0, 0x11, 'F', true)]
    [InlineData(3001, 2100, 0, 0x22, 'F', true)]
    [InlineData(3001, 2100, 14, 0x11, 'A', true)]
    [InlineData(3001, 2100, 14, 0x22, 'F', false)]
    public void Interact_GivenADeniedTransportSelection_ShouldChangeOnlyTheTurn(
        uint turns,
        int coins,
        int parkedCount,
        byte packedTerrain,
        char choice,
        bool nothingPrinted)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(turns, coins, parkedCount);
        byte[] map = GrassMap();
        Array.Fill(map, packedTerrain);
        var session = OutTradeFixture.Start(player, map, 0x3e);
        _ = InteriorDataFixture.EnterEmpty(session);
        byte[] expected = session.CaptureTransfer().Record.Bytes.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(0xac), turns + 2);

        // Act.
        OutTradeFixture.Keys(session, "TB");
        OutTradeFixture.Keys(session, choice.ToString());
        if (session.IsInteracting)
        {
            OutTradeFixture.Keys(session, " ");
        }

        // Assert.
        // 7377 leaves "Transact-Buy: " on the line; 70cf prints DS:0220 after it, but not for the closed shop.
        string line = (OutText.TransactWord + OutText.BuySellPrompt).PadRight(12)[..12] + OutText.ColonSpace;
        session.InteractionText.ShouldBe(nothingPrinted ? line + OutText.NoneLower : line);
        session.CaptureTransfer().Record.Bytes.ToArray().ShouldBe(expected);
        session.PendingSpaceDeparture.ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(14, 1)]
    public void Interact_GivenAnOwnedShuttle_ShouldLeaveFUnlistedAndAcceptItOnlyOutsideTheCap(int parkedCount, int resultingOwned)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, parkedCount);
        OutTradeFixture.Word(player, 0xa2, 1);
        var session = OutTradeFixture.Start(player, GrassMap(), 0x3e);

        // Act.
        _ = InteriorDataFixture.EnterEmpty(session);
        OutTradeFixture.Keys(session, "TB");
        var offers = session.InteractionLines;
        OutTradeFixture.Keys(session, "F");
        if (session.IsInteracting)
        {
            OutTradeFixture.Keys(session, " ");
        }

        // Assert.
        offers.ShouldNotContain("F) Shuttle 1260");
        var snapshot = session.CaptureTransfer().Record.Bytes;
        OutTradeFixture.Read(snapshot, 0xa2).ShouldBe(resultingOwned);
        OutTradeFixture.Read(snapshot, 0x24).ShouldBe(resultingOwned == 2 ? 840 : 2100);
        OutTradeFixture.Read(snapshot, 0xb0).ShouldBe(resultingOwned == 2 ? 1000 : 123);
    }

    [Fact]
    public void Interact_GivenAShuttleWithAFollowingObject_ShouldCompactTheOpaqueEntryAndKeepTheTail()
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, 2);
        OutTradeFixture.Word(player, ObjectOne, 17);
        OutTradeFixture.Word(player, ObjectOne + 4, TownX);
        OutTradeFixture.Word(player, ObjectOne + 6, TownY);
        int tail = ObjectOne + 16;
        player.AsSpan(tail + 10, 6).Fill(0x6d);
        var session = OutTradeFixture.Start(player, GrassMap());
        byte[] expected = (byte[])player.Clone();
        player.AsSpan(tail, 16).CopyTo(expected.AsSpan(ObjectOne));
        OutTradeFixture.Word(expected, 0x30, 6);
        OutTradeFixture.Word(expected, 0xaa, 1);
        OutTradeFixture.Word(expected, ObjectZero, 17);

        // Act.
        OutTradeFixture.Keys(session, "B");

        // Assert.
        var departure = session.PendingSpaceDeparture.ShouldNotBeNull();
        departure.Transfer.Record.Bytes.ToArray().ShouldBe(expected);
    }

    [Theory]
    [InlineData(11, OutText.Mount)]
    [InlineData(12, OutText.Mount)]
    [InlineData(13, OutText.BoardWord)]
    [InlineData(14, OutText.BoardWord)]
    public void Interact_GivenBoard_ShouldPrintMountForAHorseOrCartAndBoardForTheRest(int tile, string word)
    {
        // Arrange. 118d prints DS:0269 for tiles 11 and 12, otherwise DS:0270, then the vehicle name.
        byte[] record = OutVerbatimFixture.Player(0, owned: 0, tile, hits: 1);
        var session = OutVerbatimFixture.Start(record);

        // Act.
        session.Interact('B').ShouldBeTrue();

        // Assert.
        session.InteractionText.ShouldStartWith(word);
    }

    [Fact]
    public void Interact_GivenAThiefAtTheFoodCounter_ShouldFindBagsOfFoodOrBeCaught()
    {
        // Arrange.
        var session = StealFixture.Start(FoodCounter, Thief);
        int food = session.Food;

        // Act.
        StealFixture.Keys(session, "S");
        string command = session.InteractionText;
        string[] messages = [.. session.TurnMessages];

        // Assert. A thief escapes unless 5b8a rolls below 38.
        command.ShouldBe(OutText.StealWord);
        if (messages[0] == Caught)
        {
            session.Food.ShouldBe(food);
            return;
        }

        messages[1].ShouldBe(OutText.FoodBang);
        int found = int.Parse(messages[0][OutText.ThouDostFindSpace.Length..^OutText.BagsOf.Length], System.Globalization.CultureInfo.InvariantCulture);
        found.ShouldBeInRange(2, 31);
        messages[0].ShouldBe(OutText.ThouDostFindSpace + found + OutText.BagsOf);
        session.Food.ShouldBe(food + found);
    }

    [Theory]
    [InlineData(3, new[] { OutText.FindA + "n Axe" })]
    [InlineData(2, new[] { OutText.FindA + " Mace" })]
    [InlineData(4, new[] { OutText.FindA, "Rope & Spikes" })]
    public void Interact_GivenAStealAtTheWeaponCounter_ShouldUseTheArticleAndLineBreakOf5bfa(int weapon, string[] expected)
    {
        // Arrange. Retry until the thief escapes with the wanted DS:277e weapon.
        static OutSession Begin(TimeProvider clock) => StealFixture.Start(WeaponCounter, Thief, clock);

        // Act.
        var (session, messages) = Escape(Begin, found => StealFixture.Read(found, StealFixture.Weapons + 2 * weapon) == 1);
        int stolen = Enumerable.Range(1, 15).Sum(weapon => StealFixture.Read(session, StealFixture.Weapons + 2 * weapon));

        // Assert.
        messages.ShouldBe(expected);
        stolen.ShouldBe(1);
    }

    [Fact]
    public void Interact_GivenAStealAtTheArmourCounter_ShouldPrefixAOnlyForArmourFive()
    {
        // Arrange.
        static OutSession Begin(TimeProvider clock) => StealFixture.Start(ArmourCounter, Thief, clock);

        // Act.
        var (session, messages) = Escape(Begin);
        int armour = Enumerable.Range(1, 5).Single(index => StealFixture.Read(session, StealFixture.Armours + 2 * index) == 1);

        // Assert.
        messages.ShouldBe([OutText.ThouDostFindSpace + (armour == 5 ? OutText.ArticleA : "") + ArmourNames[armour]]);
    }

    [Fact]
    public void Interact_GivenAThiefIsCaught_ShouldAlertGuardsShopsAndEveryLaterSteal()
    {
        // Arrange.
        var session = StealFixture.Start(FoodCounter, Fighter);

        // Act. The adjacent guard attacks on the same turn that 5b8a sets [ad46].
        string[] caught = Attempt(session, "S", messages => messages[0] == Caught);
        int food = session.Food;
        var later = new List<string>();
        for (int i = 0; i < 10; i++)
        {
            StealFixture.Keys(session, "S");
            later.Add(session.TurnMessages[0]);
        }

        int foodAfter = session.Food;
        StealFixture.Keys(session, "T");

        // Assert.
        caught[0].ShouldBe(Caught);
        caught[1].ShouldBe(OutText.AttackedByGuard);
        later.ShouldAllBe(message => message == Caught);
        foodAfter.ShouldBe(food);
        session.InteractionText.ShouldBe(OutText.TransactWord);
        session.TurnMessages[0].ShouldBe(OutText.NoTalk);
    }

    [Fact]
    public void Interact_GivenAStealAwayFromACounter_ShouldPrintNothingHereWithSound1()
    {
        // Arrange.
        var session = StealFixture.Start(0x04, Thief);
        session.TakeSounds();

        // Act.
        StealFixture.Keys(session, "S");

        // Assert.
        session.InteractionText.ShouldBe(OutText.StealWord + OutText.NothingHere);
        session.TurnMessages.ShouldBeEmpty();
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Interact_GivenAStealOutdoors_ShouldPrintAQuestionMarkWithSound1()
    {
        // Arrange.
        byte[] record = InteriorDataFixture.Player(StealFixture.Location);
        StealFixture.Word(record, 0x38, 1);
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 2), StealFixture.Files(record, InteriorDataFixture.Layouts()), DungeonDataFixture.Clock);
        session.TakeSounds();

        // Act.
        bool handled = session.Interact('S');

        // Assert.
        handled.ShouldBeTrue();
        session.InteractionText.ShouldBe(OutText.StealWord + OutText.Query);
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Interact_GivenSellingAtTheTavern_ShouldShowTheBannerAndPlentyOfBoozeWithoutChangingState()
    {
        // Arrange.
        var session = TavernFixture.Start(coins: 100);
        TavernFixture.Keys(session, "TS");

        // Act.
        var screen = session.InteractionLines;
        string prompt = session.InteractionText;
        TavernFixture.Keys(session, " ");

        // Assert.
        screen.ShouldBe(
        [
            TavernFixture.Text(Banner).PadLeft(0xe + TavernFixture.Text(Banner).Length), "", "", "",
            new string(' ', 8) + "We have plenty of booze",
            new string(' ', 0x11) + "already!"
        ]);
        prompt.ShouldEndWith(OutText.NoneLower);
        session.InteractionText.ShouldEndWith(OutText.NoneLower);
        TavernFixture.Coins(session).ShouldBe(100);
        session.TakeSounds().ShouldBe([]);
    }

    [Fact]
    public void Interact_GivenBuyingAtTheTavernWithoutCoins_ShouldBeBrokeWithNoSound()
    {
        // Arrange.
        var session = TavernFixture.Start(coins: 0);
        session.TakeSounds();

        // Act.
        TavernFixture.Keys(session, "TB");
        var screen = session.InteractionLines;
        TavernFixture.Keys(session, " ");

        // Assert.
        screen.ShouldContain(new string(' ', 0xc) + "Thou art broke!");
        screen.ShouldContain(new string(' ', 8) + "Come back when thou hast");
        screen.ShouldContain(new string(' ', 10) + "some money to spend.");
        session.InteractionText.ShouldEndWith(OutText.NoneLower);
        session.TakeSounds().ShouldBe([]);
    }

    [Fact]
    public void Interact_GivenBuyingAtTheTavern_ShouldCostOneCoinAndPrintTheKeeperLines()
    {
        // Arrange. A very low roll cannot be forced, so only the first screen and the cost are asserted here.
        var session = TavernFixture.Start(coins: 100);

        // Act.
        TavernFixture.Keys(session, "TB");
        var screen = session.InteractionLines;
        string prompt = session.InteractionText;

        // Assert.
        screen.ShouldContain(new string(' ', 8) + "The tavern keeper sayeth:");
        screen.ShouldContain(new string(' ', 9) + "Here, have a cold one!");
        prompt.ShouldEndWith("ale");
        TavernFixture.Coins(session).ShouldBe(99);
    }

    [Fact]
    public void Interact_GivenBuyingAtTheTavernAcrossManySeeds_ShouldDrawOneThenTwoRollsAndShowTheMatchingTip()
    {
        // Arrange and Act. Each record seed gives a different stream; the draw order is 1..255 then 11..89, divided by ten.
        int tips = 0, plain = 0;
        for (int value = 0; value < 4000; value += 7)
        {
            ushort seed = (ushort)value;
            int expected = Mirror(seed);
            var session = TavernFixture.Start(coins: 100, seed: seed);
            TavernFixture.Keys(session, "TB ");

            // Assert.
            if (expected == 0)
            {
                plain++;
                session.IsInteracting.ShouldBeFalse();
                session.InteractionText.ShouldEndWith("ale");
                continue;
            }

            tips++;
            session.IsInteracting.ShouldBeTrue();
            session.InteractionText.ShouldEndWith("ale");
            string screen = string.Join('\n', session.InteractionLines);
            screen.ShouldContain(TavernFixture.Text(0xdcc));
            screen.ShouldContain(expected switch
            {
                1 => TavernFixture.Text(0xe1a),
                2 => TavernFixture.Text(0xe6c),
                3 => TavernFixture.Text(0xe89),
                4 => TavernFixture.Text(0xef7),
                5 => TavernFixture.Text(0xf12),
                6 => TavernFixture.Text(0xf34),
                7 => TavernFixture.Text(0xf6f),
                _ => TavernFixture.Text(Story1)
            });
        }

        tips.ShouldBeGreaterThan(0);
        plain.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Interact_GivenAMondainTip_ShouldShowTwoPagesThenEnd()
    {
        // Arrange.
        ushort seed = TavernFixture.Seeded(8);
        var session = TavernFixture.Start(coins: 100, seed: seed);

        // Act.
        TavernFixture.Keys(session, "TB ");
        var first = session.InteractionLines;
        TavernFixture.Keys(session, " ");
        var second = session.InteractionLines;
        TavernFixture.Keys(session, " ");

        // Assert.
        first.ShouldContain(l => l.Contains(TavernFixture.Text(Story1), StringComparison.Ordinal));
        first.ShouldNotContain(l => l.Contains(TavernFixture.Text(Story2), StringComparison.Ordinal));
        second.ShouldContain(l => l.Contains(TavernFixture.Text(Story2), StringComparison.Ordinal));
        second.ShouldNotContain(l => l.Contains(TavernFixture.Text(0xdcc), StringComparison.Ordinal));
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldEndWith("ale");
    }

    [Theory]
    [InlineData(0, Wench)]
    [InlineData(1, Lecher)]
    public void Interact_GivenASexTip_ShouldAppendTheDosWordToTheSameRow(int sex, int word)
    {
        // Arrange.
        ushort seed = TavernFixture.Seeded(2);
        var session = TavernFixture.Start(coins: 100, seed: seed, sex: sex);

        // Act.
        TavernFixture.Keys(session, "TB ");

        // Assert.
        session.InteractionLines.ShouldContain(new string(' ', 0xb) + TavernFixture.Text(0xe6c) + TavernFixture.Text(word));
    }

    [Theory]
    [InlineData(30, 29)]
    [InlineData(5, 5)]
    public void Interact_GivenDrinkingPastStaminaNextToACourtier_ShouldHalveCoinsAndCostWisdomThenRollTheTip(int wisdom, int expected)
    {
        // Arrange. Stamina 4 allows one drink; the second one seduces.
        var session = TavernFixture.Start(coins: 100, stamina: 4, wisdom: wisdom, courtier: true);
        TavernFixture.Keys(session, "TB ");
        session.InteractionLines.ShouldNotContain(l => l.Contains(TavernFixture.Text(Seduced), StringComparison.Ordinal));
        while (session.IsInteracting)
        {
            TavernFixture.Keys(session, " ");
        }

        // Act. The second drink screen is followed by the seduction screen, which changes nothing until its key.
        TavernFixture.Keys(session, "TB");
        var drink = session.InteractionLines;
        TavernFixture.Keys(session, " ");
        var seduced = session.InteractionLines;
        int before = TavernFixture.Coins(session);
        TavernFixture.Keys(session, " ");

        // Assert. Two drinks cost two coins before the halving.
        drink.ShouldNotContain(l => l.Contains(TavernFixture.Text(Seduced), StringComparison.Ordinal));
        seduced.ShouldContain(l => l.Contains(TavernFixture.Text(Seduced), StringComparison.Ordinal));
        before.ShouldBe(98);
        TavernFixture.Coins(session).ShouldBe(49);
        TavernFixture.Wisdom(session).ShouldBe(expected);
    }

    [Fact]
    public void Interact_GivenDrinkingPastStaminaWithoutACourtier_ShouldNotSeduce()
    {
        // Arrange.
        var session = TavernFixture.Start(coins: 100, stamina: 4, courtier: false);

        // Act.
        for (int drink = 0; drink < 3; drink++)
        {
            TavernFixture.Keys(session, "TB ");
            while (session.IsInteracting)
            {
                session.InteractionLines.ShouldNotContain(l => l.Contains(TavernFixture.Text(Seduced), StringComparison.Ordinal));
                TavernFixture.Keys(session, " ");
            }
        }

        // Assert.
        TavernFixture.Coins(session).ShouldBe(97);
    }
}
