using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class CampaignTests
{
    private const int Data = 0xd680, ActorTable = 0x31dc;
    private const int Quest1 = 0x3c, FirstGem = 0x4c, Vehicles = 0x96;
    private static OutHandoff Handoff => new(VideoAdapter.Ega, 2);

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    public void Transact_OddCastleServiceAndRepeatedLandmark_ReportsOnlyMatchingQuest(int castle)
    {
        // Arrange.
        int quest = 0x3a + 2 * castle;
        int landmarkIndex = 8 - castle;
        int location = 32 + castle;
        byte[] player = Player(98, 88);
        Word(player, 0x1c, 10);
        Word(player, 0xa8, landmarkIndex);
        byte[] exe = Castle(location, 98, 88);
        Location(
            exe,
            41 + landmarkIndex,
            99,
            88);
        Word(exe, Data + 0x3708 + 2 * landmarkIndex, 3);
        byte[] layout = Layout(location);
        var session = Start(player, exe, layout);

        // Act.
        _ = session.Enter();
        _ = session.Interact('T'); // Not at the throne.
        string[] wrongTile = [.. session.TurnMessages];
        _ = session.Move(OutDirection.East);
        Keys(session, "TSx");
        bool offerStillOpen = session.IsInteracting;
        int pending = Read(session, quest);
        Keys(session, "\rTS");
        string[] already = [.. session.TurnMessages];
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.East);
        var landmark = session.Enter();
        Keys(session, " ");
        int done = Read(session, quest);
        _ = session.Move(OutDirection.West);
        _ = session.Enter();
        _ = session.Move(OutDirection.East);
        Keys(session, "T ");

        // Assert.
        wrongTile.ShouldBe([OutText.NotHere]);
        offerStillOpen.ShouldBeTrue();
        pending.ShouldBe(-1);
        already.ShouldContain(OutText.ForMeAlready);
        landmark.ShouldBeOfType<OutEnterResult.Landmark>();
        done.ShouldBe(1);
        Read(session, quest).ShouldBe(0);
        Read(session, quest + 2).ShouldBe(0);
        Read(session, 0x1c).ShouldBe(10);
        Read(session, 0x18).ShouldBe(21);
    }

    [Fact]
    public void Transact_AlertedAfterKillingJester_DoesNotReportCompletedQuest()
    {
        // Arrange.
        byte[] player = Player(39, 39);
        Word(player, Quest1, 1);
        byte[] exe = Castle(33, 39, 39);
        Actor(exe, 0, 0x13, 0, 8);
        var session = Start(player, exe, Layout(33));

        // Act.
        _ = session.Enter();
        _ = session.BeginAttack(OutDirection.North);
        _ = session.Move(OutDirection.East);
        Keys(session, "T");

        // Assert.
        session.InteractionText.ShouldBe(OutText.TransactKing);
        session.TurnMessages.ShouldBe([OutText.Rejects]);
        session.IsInteracting.ShouldBeFalse();
        Read(session, Quest1).ShouldBe(1);
        Read(session, 0x18).ShouldBe(10);
    }

    [Fact]
    public void Transact_KingPence_UsesCopperAndIntegerHitPointReward()
    {
        // Arrange.
        byte[] player = Player(39, 39);
        Word(player, 0x24, 10);
        Word(player, 0x38, 1);
        var session = Start(player, Castle(33, 39, 39), Layout(33));

        // Act.
        _ = session.Enter();
        _ = session.Move(OutDirection.East);
        session.TakeSounds();
        Keys(session, "TP11\r");
        string[] refused = [.. session.TurnMessages];
        int[] refusedSounds = [.. session.TakeSounds()];
        Keys(session, "TP3\r");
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
        Read(session, Quest1).ShouldBe(0);
    }

    [Fact]
    public void Transact_KingQuestRequestAndReward_PlaceTheDosTextsAtTheirCells()
    {
        // Arrange. Castle 1 sends the player to a landmark and pays in strength (7526, 78af, 769d).
        byte[] player = Player(39, 39);
        Word(player, 0x38, 1);
        byte[] exe = Castle(33, 39, 39);
        Location(exe, 48, 99, 88);
        var session = Start(player, exe, Layout(33));
        _ = session.Enter();
        _ = session.Move(OutDirection.East);

        // Act.
        Keys(session, "TS");
        var request = session.InteractionCells.ToArray();
        string requestPrompt = session.InteractionText;
        var requestCursor = session.CursorCell;
        string[] lines = [.. session.TurnMessages];
        Keys(session, " ");
        int pending = Read(session, Quest1);
        Word(player, Quest1, 1);
        var rewarded = Start(player, exe, Layout(33));
        _ = rewarded.Enter();
        _ = rewarded.Move(OutDirection.East);
        Keys(rewarded, "T");
        var reward = rewarded.InteractionCells.ToArray();

        // Assert.
        lines.ShouldBe([OutText.OfferFirst, OutText.OfferSecond]);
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
    public void Unlock_InACastleAwayFromALock_PrintsUnlockWhatAndRequestsSoundOne()
    {
        // Arrange. 7c31: DS:0ce3 with sound 1 unless the cell below the player is a west or east lock.
        byte[] player = Player(39, 39);
        Word(player, 0x38, 1);
        var session = Start(player, Castle(33, 39, 39), Layout(33));
        _ = session.Enter();
        session.TakeSounds();

        // Act.
        Keys(session, "U");

        // Assert.
        session.InteractionText.ShouldBe(OutText.UnlockWord + OutText.UnlockWhat);
        session.TakeSounds().ShouldBe([1]);
    }

    [Theory]
    [InlineData(41, 0, new[] { "        You feel a strong magic", "            surrounding you!" })]
    [InlineData(47, 6, new[] { "            The sign reads:", "", "         \"GO EAST TO GO EAST!\"" })]
    public void Enter_Landmark_ShowsTheInscriptionRowsBeforeTheResult(int location, int index, string[] inscription)
    {
        // Arrange. 4ea2 places each string at its column and row; 50c6 then prints the result under it.
        byte[] exe = Castle(location, 39, 39);
        Word(exe, Data + 0x3708 + 2 * index, 1);
        var session = Start(Player(39, 39), exe);

        // Act.
        _ = session.Enter();

        // Assert.
        session.InteractionLines.ShouldBe(inscription);
    }

    [Fact]
    public void Enter_Landmarks_RequestSoundFiveForAGainAndSixForNoEffect()
    {
        // Arrange. 50c6: sound 5 after a gain, DS:0b9d with sound 6 when nothing changes; the no-gain landmark is silent.
        byte[] player = Player(39, 39);
        Word(player, 0x38, 1);
        Word(player, 0x62, 1);
        byte[] exe = Castle(43, 39, 39);
        Location(
            exe,
            47,
            40,
            39);
        var session = Start(player, exe);
        session.TakeSounds();

        // Act.
        _ = session.Enter();
        string gainScreen = session.InteractionText; // DS:0b8d or DS:0b82 and the rest are printed at the message cursor.
        Keys(session, " ");
        int[] gain = [.. session.TakeSounds()];
        _ = session.Enter();
        string repeat = session.InteractionText;
        Keys(session, " ");
        int[] noEffect = [.. session.TakeSounds()];
        _ = session.Move(OutDirection.East);
        session.TakeSounds();
        _ = session.Enter();
        Keys(session, " ");
        int[] silent = [.. session.TakeSounds()];

        // Assert.
        gain.ShouldBe([5]);
        gainScreen.ShouldContain(OutText.YouFind + " Weapon 2" + OutText.Exclaim); // 50c6 weapon gain: DS:0b82, article, name, DS:018d.
        noEffect.ShouldBe([6]);
        repeat.ShouldContain(OutText.NoEffect);
        silent.ShouldBeEmpty();
    }

    [Fact]
    public void Enter_WeaponAndNoGainLandmarks_OnlyConsecutiveRevisitSuppressesWeapon()
    {
        // Arrange.
        byte[] player = Player(39, 39);
        Word(player, 0x62, 1);
        byte[] exe = Castle(43, 39, 39);
        Location(
            exe,
            47,
            40,
            39);
        var session = Start(player, exe);

        // Act.
        _ = session.Enter();
        Keys(session, " ");
        _ = session.Enter();
        Keys(session, " ");
        int consecutive = Read(session, 0x66);
        _ = session.Move(OutDirection.East);
        _ = session.Enter();
        Keys(session, " ");
        int last = Read(session, 0xa8);
        _ = session.Move(OutDirection.West);
        _ = session.Enter();
        Keys(session, " ");

        // Assert.
        consecutive.ShouldBe(0);
        last.ShouldBe(6);
        Read(session, 0x62).ShouldBe(1);
        Read(session, 0x64).ShouldBe(1);
        Read(session, 0x66).ShouldBe(1);
        Read(session, 0xa8).ShouldBe(2);
        session.HitPoints.ShouldBe(150);
    }

    [Theory]
    [InlineData(2, 9, 3, 39, 39, 0)]
    [InlineData(4, 14, 5, 99, 39, 1)]
    [InlineData(6, 19, 7, 39, 88, 2)]
    [InlineData(8, 24, 9, 99, 88, 3)]
    public void Transact_EvenCastleRawKillAndReturn_AwardsOneGemAndClearsQuest(
        int castle,
        int rawType,
        int floor,
        byte x,
        byte y,
        int gem)
    {
        // Arrange.
        byte[] player = Player(x, y);
        Word(player, FirstGem + 2 * gem, 1);
        Word(player, 0x38, 1);
        int location = 32 + castle;
        byte[] exe = Castle(location, x, y);
        Location(
            exe,
            49,
            (byte)(x + 1),
            y);
        var session = Start(player, exe, Layout(location));
        (int Type, int Coins, int Experience)? notified = null;
        session.DungeonMonsterKilled += type => notified = (type, session.Coins, session.Experience);

        // Act.
        _ = session.Enter();
        _ = session.Move(OutDirection.East);
        Keys(session, "TS ");
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.East);
        _ = session.Enter();
        DungeonRun run = session.ActiveDungeon.ShouldNotBeNull();
        for (int level = 1; level < floor; level++)
        {
            SetLadder(run, DungeonCell.LadderDown);
            _ = session.NavigateDungeon(DungeonCommand.Climb);
        }

        // Inject well-formed raw encounters at the relevant depth, not alternate quest rules.
        var other = KillAhead(session, run, rawType - 1);
        int beforeTarget = Read(session, 0x3a + 2 * castle);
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

        _ = session.Move(OutDirection.West);
        _ = session.Enter();
        _ = session.Move(OutDirection.East);
        Keys(session, "T");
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
        Keys(session, " ");
        int afterReport = Read(session, 0x3a + 2 * castle);
        int beforeGet = session.Food;
        _ = session.Move(OutDirection.East);
        Keys(session, "GGGGGGGGG");
        int afterNine = session.Food;
        Keys(session, "G");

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
        Read(session, FirstGem + 2 * gem).ShouldBe(2);
        Enumerable.Range(0, 4).Where(index => index != gem)
            .Select(index => Read(session, FirstGem + 2 * index)).ShouldAllBe(count => count == 0);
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
    public void Board_TimeMachine_ChecksFourNonzeroWordsAfterBoarding(int missing)
    {
        // Arrange.
        byte[] player = Player(39, 39);
        for (int gem = 0; gem < 4; gem++)
        {
            Word(player, FirstGem + 2 * gem, gem == missing ? 0 : -1);
        }

        Word(player, 0xaa, 1);
        Word(player, 0xc4, 18);
        Word(player, 0xc6, 2);
        Word(player, 0xc8, 39);
        Word(player, 0xca, 39);
        var session = Start(player, DungeonDataFixture.Create());

        // Act.
        Keys(session, "B");
        var transfer = session.PendingMondainDeparture;
        var boarded = session.CaptureTransfer();
        bool awaitingKey = session.IsInteracting;
        string[] prompt = session.InteractionCells.Select(cell => cell.Text).ToArray();
        bool pollCompleted = session.PollWithoutKey();
        uint beforeKey = session.Turns;
        bool acknowledged = session.Interact(' ');
        uint afterKey = session.Turns;
        bool promptClosed = !session.IsInteracting;
        int afterKeyVehicle = Read(session, 0x30);
        int afterKeyObjects = Read(session, 0xaa);
        bool dispatched = session.Interact('X');

        // Assert.
        Read(boarded.Record, 0x30).ShouldBe(7);
        Read(boarded.Record, 0xb4).ShouldBe(18);
        Read(boarded.Record, 0xaa).ShouldBe(0);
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
            Read(session, 0x30).ShouldBe(0);
            Read(session, 0xc4).ShouldBe(18);
        }
    }

    [Theory]
    [InlineData(20, 6999, 0, true, false)]
    [InlineData(19, 7000, 0, true, false)]
    [InlineData(20, 7000, 0, true, true)]
    [InlineData(20, 7000, 9, true, false)]
    [InlineData(20, 7000, 0, false, false)]
    public void Move_PrincessFollowsThroughUnlockedDoor_UsesPreRewardThresholds(
        int vessels,
        int experience,
        int owned,
        bool woods,
        bool places)
    {
        // Arrange.
        const int castle = 33;
        byte[] player = Player(98, 88);
        Word(player, 0x26, experience - 1); // Killing the jester adds one.
        Word(player, Vehicles + 14, owned);
        byte[] exe = Castle(castle, 98, 88);
        byte[] layout = Jail();
        Actor(exe, 0, 0x13, 0, 8);
        Actor(exe, 1, 0x16, 35, 13);
        var session = Start(player, exe, layout, woods);
        // Synthetic SPACE return through the existing transfer; no flight gameplay.
        byte[] returned = session.CaptureTransfer().Record.Bytes.ToArray();
        Word(returned, 0xa6, vessels);
        session.ResumeFromTransfer(new(Handoff, new PlayerRecord(returned)));

        // Act.
        _ = session.Enter();
        var killed = session.BeginAttack(OutDirection.North);
        string[] key = [.. session.TurnMessages];
        Walk(session, OutDirection.South, 6);
        Walk(session, OutDirection.East, 31);
        Keys(session, "U");
        string[] wrong = [.. session.TurnMessages];
        var locked = session.Move(OutDirection.North);
        Walk(session, OutDirection.East, 4);
        Keys(session, "U");
        string opened = session.InteractionText;
        string[] openedLines = [.. session.TurnMessages];
        Walk(session, OutDirection.West, 35);
        uint beforeExit = session.Turns;
        var exit = session.Move(OutDirection.West);
        bool waits = session.IsInteracting;
        var princessScreen = session.InteractionCells.ToArray();
        uint atPrompt = session.Turns;
        bool princessWait = session.IsAnimating;
        bool princessRefused = !session.Interact(' ');
        int princessTicks = 0;
        while (session.IsAnimating)
        {
            _ = session.AdvanceDosTimerTick();
            princessTicks++;
        }

        Keys(session, " ");
        var saved = session.CaptureTransfer().Record;

        // Assert.
        killed.ShouldBe(OutAttackResult.Killed);
        key.ShouldContain(OutText.FoundKey);
        wrong.ShouldBe([OutText.NotCorrect, OutText.CorrectKey]);
        locked.ShouldBe(OutMoveResult.InteriorBlocked);
        opened.ShouldBe(OutText.UnlockWord);
        openedLines.ShouldBe([OutText.DoorOpen]);
        exit.ShouldBe(OutMoveResult.ExitedInterior);
        waits.ShouldBeTrue();
        // 4bd6 moves the first screen two rows down unless the player is ready for time travel; DS:31cc names her.
        int shift = vessels >= 20 && experience >= 7000 ? 0 : 2;
        princessScreen.ShouldContain(new OutTextCell(5, shift + 5, OutText.Saved1, OutTextColor.Normal));
        princessScreen.ShouldContain(new OutTextCell(5, shift + 6, OutMessageFixture.PrincessName(0) + OutText.Saved2, OutTextColor.Normal));
        princessScreen.ShouldContain(new OutTextCell(0xc, shift + 8, OutText.Saved4, OutTextColor.Normal));
        princessScreen.Length.ShouldBe(shift == 0 ? 8 : 4);
        atPrompt.ShouldBe(beforeExit);
        princessWait.ShouldBeTrue(); // 4bd6: ac2b(5) before 2141 polls for a key.
        princessRefused.ShouldBeTrue();
        princessTicks.ShouldBe(5);
        session.Turns.ShouldBe(beforeExit + 1);
        session.Zone.ShouldBe(OutZone.Overworld);
        session.HitPoints.ShouldBe(650);
        session.Coins.ShouldBe(500);
        session.Experience.ShouldBe(experience + 500);
        Read(saved, 0xa6).ShouldBe(vessels);
        Read(saved, Vehicles + 14).ShouldBe(vessels >= 20 && experience >= 7000 && owned < 9 ? owned + 1 : owned);
        Read(saved, 0xaa).ShouldBe(places ? 1 : 0);
        if (places)
        {
            Read(saved, 0xc4).ShouldBe(18);
            Read(saved, 0xc8).ShouldBeInRange(95, 104);
            Read(saved, 0xca).ShouldBeInRange(88, 92);
        }
    }

    [Theory]
    [InlineData(8, false)]
    [InlineData(10, true)]
    public void Move_PrincessOnEastDiagonal_PreservesMissingNorthEastCheck(int y, bool rewarded)
    {
        // Arrange.
        byte[] exe = Castle(33, 39, 39);
        Actor(exe, 0, 0x16, 1, y);
        var session = Start(Player(39, 39), exe, Layout(33));

        // Act.
        _ = session.Enter();
        var exit = session.Move(OutDirection.West);
        bool waits = session.IsInteracting;
        if (waits)
        {
            Keys(session, " ");
        }

        // Assert.
        exit.ShouldBe(OutMoveResult.ExitedInterior);
        waits.ShouldBe(rewarded);
        session.Coins.ShouldBe(rewarded ? 500 : 0);
    }

    [Fact]
    public void Unlock_KeyFitsEmptyWestCell_DoesNotRescueAndKeyIsLostOnReentry()
    {
        // Arrange.
        byte[] player = Player(98, 88);
        Word(player, 0x32, PlayerRecordFixture.Seed + 8);
        byte[] exe = Castle(33, 98, 88);
        Actor(exe, 0, 0x13, 0, 8);
        Actor(exe, 1, 0x16, 35, 13);
        var session = Start(player, exe, Jail());

        // Act.
        _ = session.Enter();
        _ = session.BeginAttack(OutDirection.North);
        Walk(session, OutDirection.South, 6);
        Walk(session, OutDirection.East, 31);
        Keys(session, "U");
        var enteredEmptyCell = session.Move(OutDirection.North);
        _ = session.Move(OutDirection.South);
        Walk(session, OutDirection.East, 4);
        Keys(session, "U");
        string[] wrong = [.. session.TurnMessages];
        Walk(session, OutDirection.West, 36);
        bool rescued = session.IsInteracting;
        _ = session.Enter();
        Walk(session, OutDirection.South, 6);
        Walk(session, OutDirection.East, 31);
        Keys(session, "U");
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

    private static DungeonCommandResult KillAhead(OutSession session, DungeonRun run, int type)
    {
        var target = (run.Position.X, run.Position.Y + 1);
        run.Grid[target.Item1, target.Item2] = DungeonCell.Open;
        run.Grid.SetMonster(target, type);
        run.Grid.SetHits(target, 1);
        return session.NavigateDungeon(DungeonCommand.Attack);
    }

    private static void SetLadder(DungeonRun run, DungeonCell cell) =>
        run.Grid[run.Position.X, run.Position.Y] = cell;

    private static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            while (session.IsAnimating)
            {
                _ = session.AdvanceDosTimerTick(); // The ac2b wait of 4bd6 or 7738 ends before the key is read.
            }

            _ = session.Interact(key);
        }
    }

    private static void Walk(OutSession session, OutDirection direction, int count)
    {
        for (int step = 0; step < count; step++)
        {
            _ = session.Move(direction);
        }
    }

    private static OutSession Start(byte[] player, byte[] exe, byte[]? layout = null, bool woods = false) =>
        OutSession.Start(
            Handoff,
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "OUT.EXE" => exe,
                "TCD.BIN" => layout ?? throw new FileNotFoundException(file),
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                "MAP.BIN" => Map(woods),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    private static byte[] Map(bool woods)
    {
        var map = new byte[OutMap.FileSize];
        Array.Fill(map, woods ? (byte)0x22 : (byte)0x11);
        return map;
    }

    private static byte[] Player(byte x, byte y)
    {
        byte[] player = InteriorDataFixture.Player(x, y);
        Word(player, 0x18, 10);
        Word(player, 0x1a, 99);
        Word(player, 0xaa, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), 0);
        return player;
    }

    private static byte[] Castle(int location, byte x, byte y)
    {
        byte[] exe = DungeonDataFixture.Create(location, x, y);
        exe.AsSpan(Data + ActorTable, 10 * 15 * 8).Fill(0xff);
        "QA Location\0"u8.CopyTo(exe.AsSpan(Data + 0x3740));
        for (int dungeon = 49; dungeon <= 84; dungeon++)
        {
            Word(exe, Data + 0x307c + 2 * dungeon, 0x3740);
        }

        Location(
            exe,
            location,
            x,
            y);
        return exe;
    }

    private static void Location(byte[] exe, int location, byte x, byte y)
    {
        exe[Data + 0x18c8 + location - 1] = x;
        exe[Data + 0x191c + location - 1] = y;
        Word(exe, Data + 0x307c + 2 * location, 0x3740);
    }

    private static byte[] Layout(int location)
    {
        var layout = new byte[10 * 38 * 18];
        int index = (location - 1) % 2 * 38 * 18;
        layout[index + 9] = 1;
        layout[index + 18 + 9] = 0x3e;
        layout[index + 36 + 9] = 0x39;
        return layout;
    }

    private static byte[] Jail()
    {
        var layout = new byte[10 * 38 * 18];
        for (int y = 9; y <= 15; y++)
        {
            layout[y] = 1;
        }

        for (int x = 0; x <= 35; x++)
        {
            layout[x * 18 + 15] = 1;
        }

        layout[31 * 18 + 15] = 0x3c;
        layout[35 * 18 + 15] = 0x3d;
        layout[35 * 18 + 13] = 1;
        return layout;
    }

    private static void Actor(byte[] exe, int slot, int tile, int x, int y)
    {
        int offset = Data + ActorTable + 8 * slot;
        Word(exe, offset, tile);
        Word(exe, offset + 2, x);
        Word(exe, offset + 4, y);
        Word(exe, offset + 6, 1);
    }

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    private static int Read(OutSession session, int offset) => Read(session.CaptureTransfer().Record, offset);

    private static int Read(PlayerRecord record, int offset) => BinaryPrimitives.ReadInt16LittleEndian(record.Bytes[offset..]);
}
