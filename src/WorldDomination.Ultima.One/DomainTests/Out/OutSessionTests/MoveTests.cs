using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.CampaignFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.InteriorFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutOverworldFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

public sealed class MoveTests
{
    [Theory]
    [InlineData(20, 6999, 0, true, false)]
    [InlineData(19, 7000, 0, true, false)]
    [InlineData(20, 7000, 0, true, true)]
    [InlineData(20, 7000, 9, true, false)]
    [InlineData(20, 7000, 0, false, false)]
    public void Move_GivenThePrincessFollowsThroughAnUnlockedDoor_ShouldUsePreRewardThresholds(
        int vessels,
        int experience,
        int owned,
        bool woods,
        bool places)
    {
        // Arrange.
        const int castle = 33;
        var (x, y) = InteriorDataFixture.At(castle);
        byte[] player = CampaignFixture.Player(x, y);
        CampaignFixture.Word(player, 0x26, experience - 1); // Killing the jester adds one.
        CampaignFixture.Word(player, Vehicles + 14, owned);
        var session = CampaignFixture.Start(player, Jail(), woods);
        // Synthetic SPACE return through the existing transfer; no flight gameplay.
        byte[] returned = session.CaptureTransfer().Record.Bytes.ToArray();
        CampaignFixture.Word(returned, 0xa6, vessels);
        session.ResumeFromTransfer(new(Handoff, new PlayerRecord(returned)));

        // Act.
        EnterJail(session);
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
        bool princessFramed = session.InteractionFramesBox; // 4bd6 calls 21c2: the framed clear.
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
        princessFramed.ShouldBeTrue(); // 4bd6 calls 21c2.
        princessScreen.ShouldContain(new OutTextCell(5, shift + 5, OutText.Saved1, OutTextColor.Normal));
        princessScreen.ShouldContain(new OutTextCell(5, shift + 6, "    Julia" + OutText.Saved2, OutTextColor.Normal));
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
        CampaignFixture.Read(saved, 0xa6).ShouldBe(vessels);
        CampaignFixture.Read(saved, Vehicles + 14).ShouldBe(vessels >= 20 && experience >= 7000 && owned < 9 ? owned + 1 : owned);
        // The overworld turn after the rescue may also spawn a monster (DS:16cc), so only the time machine is counted.
        int[] machines = [.. Enumerable.Range(0, CampaignFixture.Read(saved, 0xaa)).Select(index => 0xc4 + 16 * index).Where(entry => CampaignFixture.Read(saved, entry) == 18)];
        machines.Length.ShouldBe(places ? 1 : 0);
        if (places)
        {
            // 4cf9 places it at random(12,21), random(11,15) from the corner of the castle's continent.
            int left = x >= 84 ? 83 : 0, top = y >= 78 ? 77 : 0;
            CampaignFixture.Read(saved, machines[0] + 4).ShouldBeInRange(left + 12, left + 21);
            CampaignFixture.Read(saved, machines[0] + 6).ShouldBeInRange(top + 11, top + 15);
        }
    }

    [Theory]
    [InlineData(8, false)]
    [InlineData(10, true)]
    public void Move_GivenThePrincessIsOnTheEastDiagonal_ShouldPreserveTheMissingNorthEastCheck(int y, bool rewarded)
    {
        // Arrange.
        var session = CampaignFixture.Start(CampaignFixture.Player(InteriorDataFixture.At(33)), Layout(33));
        _ = EnterCastle(session);
        InteriorDataFixture.Actor(session, 0, 0x16, 1, y);

        // Act.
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

    [Theory]
    [InlineData(32, 9)]
    [InlineData(9, 2)]
    public void Move_GivenATownLayout_ShouldUseLocalCollisionAndLeaveTheWorldCoordinateUntouched(
        int location,
        int layout)
    {
        // Arrange.
        var session = InteriorFixture.Start(location);

        // Act.
        var entered = InteriorDataFixture.Enter(session);
        var spawn = session.InteriorPosition;
        byte[] initial = View(session);
        var nested = InteriorDataFixture.Enter(session);
        var npc = session.Move(OutDirection.East);
        var hidden = session.Move(OutDirection.North);
        byte[] moved = View(session);
        var marker = session.Move(OutDirection.North);
        var markerPosition = session.InteriorPosition;
        var wall = session.Move(OutDirection.West);
        var northWall = session.Move(OutDirection.North);
        var south = session.Move(OutDirection.South);
        var spawnWall = session.Move(OutDirection.South);

        // Assert.
        entered.ShouldBe(new OutEnterResult.Entered(OutZone.Town, Name(location)));
        spawn.ShouldBe((19, 17));
        InteriorFixture.Pixel(initial, 37, 17).ShouldBe((byte)((20 + layout) & 15));
        InteriorFixture.Pixel(initial, 19, 17).ShouldBe((byte)2);
        InteriorFixture.Pixel(initial, 20, 17).ShouldBe((byte)1);
        InteriorFixture.Pixel(initial, 19, 16).ShouldBe((byte)1);
        nested.ShouldBeOfType<OutEnterResult.NothingToEnter>();
        npc.ShouldBe(OutMoveResult.InteriorBlocked);
        wall.ShouldBe(OutMoveResult.InteriorBlocked);
        hidden.ShouldBe(OutMoveResult.Moved);
        InteriorFixture.Pixel(moved, 19, 17).ShouldBe((byte)1);
        InteriorFixture.Pixel(moved, 19, 16).ShouldBe((byte)2);
        marker.ShouldBe(OutMoveResult.Moved);
        markerPosition.ShouldBe((19, 15));
        south.ShouldBe(OutMoveResult.Moved);
        spawnWall.ShouldBe(OutMoveResult.InteriorBlocked);
        northWall.ShouldBe(OutMoveResult.InteriorBlocked);
        session.Position.ShouldBe(Point(location));
        session.Zone.ShouldBe(OutZone.Town);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 9);
    }

    [Theory]
    [InlineData(0, 0, "You can't walk on water!")]
    [InlineData(0, 3, "Mountains are impassable!")]
    [InlineData(5, 2, "Aircars can't pass woods!")]
    [InlineData(4, 1, "Frigates like water!")]
    [InlineData(3, 1, "Rafts like water!")]
    [InlineData(6, 1, "Can't move on land!")]
    public void Move_GivenABlockedMove_ShouldTakeTheTextFromTheDos048aMessageTable(int vehicle, int terrain, string expected)
    {
        // Arrange. The rows follow the DS:37ae table order.
        var map = OutOverworldFixture.Grass();
        map[30 * 84 + 10] = (byte)(0x10 | terrain);
        var session = OutOverworldFixture.Start(OutOverworldFixture.Player(vehicle: vehicle), map);

        // Act.
        _ = session.Move(OutDirection.East);

        // Assert.
        session.MoveText.ShouldBe(expected);
    }

    [Theory]
    [InlineData(27, "Blocked by a Hood!")]
    [InlineData(39, "Blocked by an Orc!")]
    public void Move_GivenAMoveIntoAMonster_ShouldNameItAfterTheArticle(int tile, string expected)
    {
        // Arrange. 04af: DS:378c, "n" before a vowel (b900), a space, the 0742 name and DS:018d.
        var player = OutOverworldFixture.Player();
        Object(player, 1, tile, 21, 30);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => player,
            "MAP.BIN" => OutOverworldFixture.Grass(),
            _ => EgaTiles()
        });

        // Act.
        var result = session.Move(OutDirection.East);

        // Assert.
        result.ShouldBe(OutMoveResult.Monster);
        session.MoveText.ShouldBe(expected);
    }

    [Fact]
    public void Move_GivenAMoveIntoTileFortySeven_ShouldEndTheLineBeforeTheName()
    {
        // Arrange. 04af calls add3 and 9fd6(1,0x18) after "Blocked by a" and its space only for tile 0x2f,
        // so the name and DS:018d start the next line.
        var player = OutOverworldFixture.Player();
        Object(player, 1, 47, 21, 30);
        var session = OutOverworldFixture.Start(player);

        // Act.
        var result = session.Move(OutDirection.East);

        // Assert.
        result.ShouldBe(OutMoveResult.Monster);
        session.CommandLine.ShouldBe(session.MoveText);
        session.MoveText.ShouldEndWith(" ");
        session.TurnMessages[0].ShouldBe("Wandering warlock" + OutText.Exclaim); // The monster then attacks.
    }

    [Theory]
    [InlineData(0, 1, 23, OutMoveResult.Monster)]
    [InlineData(0, 3, 0, OutMoveResult.Mountains)]
    [InlineData(0, 0, 0, OutMoveResult.Water)]
    [InlineData(0, 3, 11, OutMoveResult.Moved)]
    [InlineData(0, 1, 47, OutMoveResult.Monster)]
    [InlineData(0, 1, 48, OutMoveResult.Moved)]
    [InlineData(1, 0, 0, OutMoveResult.Water)]
    [InlineData(2, 0, 0, OutMoveResult.Water)]
    [InlineData(3, 1, 0, OutMoveResult.RaftNeedsWater)]
    [InlineData(3, 0, 0, OutMoveResult.Moved)]
    [InlineData(4, 1, 0, OutMoveResult.FrigateNeedsWater)]
    [InlineData(4, 0, 0, OutMoveResult.Moved)]
    [InlineData(5, 2, 0, OutMoveResult.Woods)]
    [InlineData(5, 0, 0, OutMoveResult.Moved)]
    [InlineData(6, 1, 0, OutMoveResult.CannotMoveOnLand)]
    [InlineData(7, 0, 0, OutMoveResult.Water)]
    public void Move_GivenTerrainAndObjectRestrictions_ShouldCountTheArrowEvenWhenBlocked(
        int vehicle, int terrain, int objectTile, OutMoveResult expected)
    {
        // Arrange.
        var player = OutOverworldFixture.Player(vehicle: vehicle);
        var map = OutOverworldFixture.Grass();
        map[30 * 84 + 10] = (byte)(0x10 | terrain); // Target is east of x=20, the low nibble.
        if (objectTile != 0)
        {
            Object(player, 1, objectTile, 21, 30);
        }

        var session = OutOverworldFixture.Start(player, map);

        // Act.
        var result = session.Move(OutDirection.East);
        var position = session.Position;
        uint turns = session.Turns;

        // Assert.
        result.ShouldBe(expected);
        position.ShouldBe((expected == OutMoveResult.Moved ? 21 : 20, 30));
        turns.ShouldBe(1U);
    }

    [Theory]
    [InlineData(167, 76, OutDirection.East, 0, 153)]
    [InlineData(0, 77, OutDirection.West, 167, 0)]
    [InlineData(20, 0, OutDirection.North, 20, 155)]
    [InlineData(20, 155, OutDirection.South, 20, 0)]
    public void Move_GivenAMoveAcrossTheOuterMapEdge_ShouldUseTheDosCommittedPosition(int x, int y, OutDirection direction, int endX, int endY)
    {
        // Arrange.
        var player = OutOverworldFixture.Player(x, y);
        var map = OutOverworldFixture.Grass();
        // The committed X-seam destination can be mountainous, while the checked tile is grass.
        if (x != endX)
        {
            map[endY * 84 + endX / 2] = 0x33;
        }

        var session = OutOverworldFixture.Start(player, map);

        // Act.
        var result = session.Move(direction);
        var position = session.Position;
        byte playerCell = OutOverworldFixture.Cell(Render(session), 9, 4);

        // Assert.
        result.ShouldBe(OutMoveResult.Moved);
        position.ShouldBe((endX, endY));
        playerCell.ShouldBe((byte)10);
    }

    [Fact]
    public void Move_GivenTheNextContinentIsEntered_ShouldRemoveOldMonstersButNotParkedVehicles()
    {
        // Arrange.
        var player = OutOverworldFixture.Player(x: 83, y: 30);
        Object(player, 1, 21, 82, 30);
        Object(player, 2, 11, 83, 30);
        Object(player, 3, 22, 85, 30);
        var session = OutOverworldFixture.Start(player);

        // Act.
        session.Move(OutDirection.East);
        var pixels = Render(session);
        var actual = new[]
        {
            OutOverworldFixture.Cell(pixels, 7, 4), OutOverworldFixture.Cell(pixels, 8, 4), OutOverworldFixture.Cell(pixels, 9, 4), OutOverworldFixture.Cell(pixels, 10, 4)
        };

        // Assert.
        actual.ShouldBe(new byte[] { 1, 11, 10, 6 });
    }

    [Fact]
    public void Move_GivenAnInvalidDirection_ShouldNotAdvanceTheTurn()
    {
        // Arrange.
        var session = OutOverworldFixture.Start();

        // Act.
        var ex = Record.Exception(() => session.Move((OutDirection)0));
        uint turns = session.Turns;

        // Assert.
        ex.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("direction");
        turns.ShouldBe(0U);
    }

    [Fact]
    public void Move_GivenABlockedMoveWithSoundOn_ShouldQueueSoundZeroOnce()
    {
        // Arrange.
        var map = OutSoundFixture.Grass();
        map[30 * 84 + 10] = 0x10; // Water east of the player.
        var session = OutSoundFixture.Start(soundOn: true, map: map);

        // Act.
        session.Move(OutDirection.East);
        var first = session.TakeSounds();
        var second = session.TakeSounds();

        // Assert.
        first.ShouldBe([0]);
        second.ShouldBeEmpty();
    }

    [Fact]
    public void Move_GivenAMoveOnFootWithSoundOn_ShouldQueueSoundFour()
    {
        // Arrange.
        var session = OutSoundFixture.Start(soundOn: true);

        // Act.
        session.Move(OutDirection.East);

        // Assert.
        session.TakeSounds().ShouldBe([4]);
    }

    [Fact]
    public void Move_GivenARaftWithSoundOn_ShouldBeSilent()
    {
        // Arrange.
        var map = OutSoundFixture.Grass();
        map[30 * 84 + 10] = 0x10;
        var session = OutSoundFixture.Start(soundOn: true, map: map, vehicle: 3);

        // Act.
        session.Move(OutDirection.East);

        // Assert.
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Move_GivenSoundOff_ShouldQueueNothing()
    {
        // Arrange.
        var session = OutSoundFixture.Start(soundOn: false);

        // Act.
        session.Move(OutDirection.East);
        session.UnknownKey('?');

        // Assert.
        session.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Move_GivenAnEnemyIsTwoTilesAway_ShouldUseTheCommittedPositionForTheSameTurnAttack()
    {
        // Arrange.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x32, SeedAtFixtureMidnight + 1);
        AddObject(record, 1, 19, 59, 22, 10);
        byte[] map = OverworldSurvivalFixture.Grass();
        map[21 * 84 + 28] = 0x13; // Mountain immediately north of (57,22).
        var session = OverworldSurvivalFixture.Start(record, map);

        // Act.
        var blocked = session.Move(OutDirection.North);
        int beforeMove = session.HitPoints;
        var withFreshSeed = OverworldSurvivalFixture.Start(record, map);
        var moved = withFreshSeed.Move(OutDirection.East);

        // Assert.
        blocked.ShouldBe(OutMoveResult.Mountains);
        beforeMove.ShouldBe(150);
        session.Turns.ShouldBe(StartingTurns + 1);
        moved.ShouldBe(OutMoveResult.Moved);
        withFreshSeed.Position.ShouldBe((58, 22));
        withFreshSeed.HitPoints.ShouldBe(137);
        withFreshSeed.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void Move_GivenALongNamedAttackerHits_ShouldPutHitOnTheDamageLine()
    {
        // Arrange. Same rolls as Move_EnemyTwoTilesAway, but tile 25's damage factor of 3 turns the hit into 6.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x32, SeedAtFixtureMidnight + 1);
        AddObject(record, 1, 25, 59, 22, 10);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        session.Move(OutDirection.East);

        // Assert.
        session.HitPoints.ShouldBe(144);
        session.TurnMessages.ShouldBe(
            ["Pirate ship" + OutText.Attacks, OutText.HitPrefix + " 6" + OutText.DamageWord]); // a966 pads to two digits.
    }

    [Fact]
    public void Move_GivenTheNextCommand_ShouldClearThePreviousAttackMessages()
    {
        // Arrange.
        byte[] record = OverworldSurvivalFixture.Player();
        AddObject(record, 1, 47, 60, 22, 10);
        byte[] map = OverworldSurvivalFixture.Grass();
        map[22 * 84 + 29] = 0x31;
        var session = OverworldSurvivalFixture.Start(record, map);
        session.Pass();
        _ = RunAnimation(session); // The attacker's ray (81fc) ends before the next key is taken.

        // Act.
        session.Move(OutDirection.West);

        // Assert. At four squares the attacker only chases.
        session.TurnMessages.ShouldBeEmpty();
    }
}
