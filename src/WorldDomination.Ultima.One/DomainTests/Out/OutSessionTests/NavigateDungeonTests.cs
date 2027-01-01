using WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;
using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.DungeonCombatFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.DungeonChestLabelFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.DungeonKillSpellLineFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.DungeonNavigationFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// <para>The free turning option (U1-12, opt-in): after a turn in a dungeon the monsters wait; every other command, and the default, keep the DOS rule.</para>
/// <para>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</para>
/// <para>
/// What row 24 shows after a dungeon kill that finds no coins: 0953 prints "Thou dost find: " and 0761 prints nothing, so
/// bd65 leaves the prefix open with the cursor at column 1. Nothing else prints until the monsters act (8ac9, from 8ceb) and
/// then draw_dungeon_view (3750, from the main loop at 7751) names what it draws with ac0a; the first such print lands
/// over the prefix and every later one is on a row of its own.
/// </para>
/// <para>
/// 0953 prints "Hit! " (DS:01ac) before every dungeon kill except the Kill spell (damage 10000, checked at 0a35), which prints
/// "&lt;name&gt; destroyed!" (DS:01b2) with no prefix.
/// </para>
/// <para>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </para>
/// </summary>
public sealed class NavigateDungeonTests : OutSessionTestsBase
{
    [Fact]
    public void NavigateDungeon_GivenFreeTurningIsOff_ShouldLetTheMonsterChaseAsInDos()
    {
        // Arrange.
        var (session, start) = StartWithAChaser();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.TurnLeft);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Turned);
        MonsterCell(session).ShouldNotBe(start);
    }

    [Theory]
    [InlineData(DungeonCommand.TurnLeft)]
    [InlineData(DungeonCommand.TurnRight)]
    [InlineData(DungeonCommand.TurnAround)]
    public void NavigateDungeon_GivenFreeTurningIsOn_ShouldKeepTheMonsterWaitingButStillCountTheTurn(DungeonCommand command)
    {
        // Arrange.
        var (session, start) = StartWithAChaser();
        session.FreeTurning = true;
        uint turns = session.Turns;

        // Act.
        var result = session.NavigateDungeon(command);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Turned);
        MonsterCell(session).ShouldBe(start);
        session.Turns.ShouldBe(turns + 1u);
    }

    [Fact]
    public void NavigateDungeon_GivenFreeTurningIsOnAndAPass_ShouldLetTheMonsterStillChase()
    {
        // Arrange.
        var (session, start) = StartWithAChaser();
        session.FreeTurning = true;

        // Act.
        _ = session.NavigateDungeon(DungeonCommand.Pass);

        // Assert.
        MonsterCell(session).ShouldNotBe(start);
    }

    [Fact]
    public void NavigateDungeon_GivenATurnAndLeavingAndEnteringAgain_ShouldAddCellsAndSurviveReentry()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();
        int atEntry = session.DungeonMaps[0].SeenCount;

        // Act.
        _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        int turned = session.DungeonMaps[0].SeenCount;
        ReturnToTheLadder(session);
        var exit = session.NavigateDungeon(DungeonCommand.Climb);
        _ = session.EnterDungeon();
        var again = session.DungeonMaps.ShouldHaveSingleItem();

        // Assert.
        turned.ShouldBeGreaterThan(atEntry);
        exit.ShouldBe(DungeonCommandResult.Exited);
        again.SeenCount.ShouldBeGreaterThanOrEqualTo(turned);
    }

    [Fact]
    public void NavigateDungeon_GivenAFoundSecretDoorThenLeavingAndComingBack_ShouldHideItAgainUntilSearchedFor()
    {
        // Arrange. A secret door right ahead of the player on the entry level.
        var (session, _, _) = StartInDungeon();
        var run = session.ActiveDungeon.ShouldNotBeNull();
        var (dx, dy) = DungeonRun.Delta(run.Facing);
        var door = (X: run.Position.X + dx, Y: run.Position.Y + dy);
        run.Grid[door.X, door.Y] = DungeonCell.SecretDoor;
        _ = session.NavigateDungeon(DungeonCommand.Pass);
        var seen = session.DungeonMaps[0].At(door.X, door.Y);

        // Act.
        _ = session.NavigateDungeon(DungeonCommand.Search);
        var found = session.DungeonMaps[0].At(door.X, door.Y);
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        var afterLeaving = session.DungeonMaps[0].At(door.X, door.Y);

        // Assert. Seen hidden, found with I, hidden again as soon as the level is left.
        seen.ShouldBe(DungeonMapFeature.SecretDoor);
        found.ShouldBe(DungeonMapFeature.FoundSecretDoor);
        afterLeaving.ShouldBe(DungeonMapFeature.SecretDoor);
    }

    [Fact]
    public void NavigateDungeon_GivenALevelGeneratedAgain_ShouldHideTheFoundSecretDoors()
    {
        // Arrange. A found secret door on the map, then a fresh visit (a new grid).
        var (session, _, _) = StartInDungeon();
        var run = session.ActiveDungeon.ShouldNotBeNull();
        var (dx, dy) = DungeonRun.Delta(run.Facing);
        var door = (X: run.Position.X + dx, Y: run.Position.Y + dy);
        run.Grid[door.X, door.Y] = DungeonCell.SecretDoor;
        _ = session.NavigateDungeon(DungeonCommand.Pass);
        _ = session.NavigateDungeon(DungeonCommand.Search);
        var found = session.DungeonMaps[0].At(door.X, door.Y);

        // Act. Out and back in: the level is generated again, here without the door in view.
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        _ = session.EnterDungeon();
        var again = session.DungeonMaps[0].At(door.X, door.Y);

        // Assert.
        found.ShouldBe(DungeonMapFeature.FoundSecretDoor);
        again.ShouldNotBe(DungeonMapFeature.FoundSecretDoor); // The planted door is not in the generated level, so the cell shows what is there now; leaving pins the hidden value.
    }

    [Fact]
    public void NavigateDungeon_GivenAForceFieldCreatedThenTheDungeonLeftAndEntered_ShouldDropItFromTheMap()
    {
        // Arrange. A field right ahead of the entry (the cell south of it is always open in the layout), as Create makes one.
        var (session, _, _) = StartInDungeon();
        var run = session.ActiveDungeon.ShouldNotBeNull();
        run.Grid[1, 2] = DungeonCell.Field;
        _ = session.NavigateDungeon(DungeonCommand.Pass);
        var created = session.DungeonMaps[0].At(1, 2);

        // Act. Out and back in: level 1 is generated again, without the field.
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        _ = session.EnterDungeon();

        // Assert (#187).
        created.ShouldBe(DungeonMapFeature.ForceField);
        session.DungeonMaps[0].At(1, 2).ShouldBe(DungeonMapFeature.Open);
    }

    [Fact]
    public void NavigateDungeon_GivenAnAttackKillsWhileAChestIsVisibleAhead_ShouldOverwriteThePrefixFromColumnOneWithTheLabel()
    {
        // Arrange.
        var session = DungeonChestLabelFixture.Arrange(run => run.Grid.SetItem((1, 3), DungeonLevel.Chest));

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert. 3c13 prints "Chest" at column 1 over "Thou ".
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Chestdost find: "]);
        session.MessageRows[3].ShouldBe("");
    }

    [Fact]
    public void NavigateDungeon_GivenAnAttackKillsWhileStandingOnAChest_ShouldOverwriteThePrefixFromColumnOneWithTheLabel()
    {
        // Arrange.
        var session = DungeonChestLabelFixture.Arrange(run => run.Grid.SetItem(run.Position, DungeonLevel.Chest));

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert. 3911-3916: draw_chest runs for the cell underfoot.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Chestdost find: "]);
    }

    [Fact]
    public void NavigateDungeon_GivenAnAttackKillsWithNothingToDraw_ShouldLeaveThePrefixOpenWithTheCursorAtColumnOne()
    {
        // Arrange.
        var session = DungeonChestLabelFixture.Arrange(_ => { });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!"]);
        session.MessageRows[3].ShouldBe("Thou dost find: ");
    }

    [Fact]
    public void NavigateDungeon_GivenAnAttackKillsWithAVisibleMonsterAndChest_ShouldGiveTheFirstLabelTheOverwriteAndTheChestLabelItsOwnRow()
    {
        // Arrange. 3ba5 names the monster at depth 2 before 3c13 names the chest at depth 3, so draw order decides.
        var session = DungeonChestLabelFixture.Arrange(run =>
        {
            run.Grid.SetMonster((1, 4), Thief);
            run.Grid.SetHits((1, 4), 14);
            run.Grid.SetItem((1, 3), DungeonLevel.Chest);
            run.Grid[1, 4] = DungeonCell.Open;
        });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Thiefdost find: ", "Chest"]);
    }

    [Fact]
    public void NavigateDungeon_GivenAnAttackKillsAndAnAdjacentMonsterActsBeforeTheView_ShouldGiveItsMessageTheOverwriteAndTheChestLabelItsOwnRow()
    {
        // Arrange. 8ac9 runs before 3750: the attack's first print (873d: "Attacked by ") is the first text after bd65.
        var session = DungeonChestLabelFixture.Arrange(run =>
        {
            run.Grid[2, 1] = DungeonCell.Open;
            run.Grid.SetMonster((2, 1), Thief);
            run.Grid.SetHits((2, 1), 14);
            run.Grid.SetItem((1, 3), DungeonLevel.Chest);
        });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldBe(["Hit! Ranger killed!", "Attacked by Thief!", "Missed!", "Chest"]);
    }

    [Fact]
    public void NavigateDungeon_GivenEntryIdleAndABlockedMove_ShouldRunActorsOnEveryCompletedTurn()
    {
        // Arrange.
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? DungeonDataFixture.Player() : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);

        // Act.
        session.EnterDungeon();
        _ = DungeonDataFixture.MonsterAhead(session, Ranger, 10);
        session.Pass();
        for (int i = 0; i < 1499; i++)
        {
            session.PollWithoutKey();
        }

        uint beforeTimeout = session.Turns;
        bool timeout = session.PollWithoutKey();
        var result = session.NavigateDungeon(DungeonCommand.Forward);

        // Assert.
        beforeTimeout.ShouldBe(PlayerRecordFixture.Turns + 2);
        timeout.ShouldBeTrue();
        result.ShouldBe(DungeonCommandResult.Blocked);
        session.DungeonPosition.ShouldBe((1, 1));
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 4);
        session.Food.ShouldBe(PlayerRecordFixture.Food);
        session.TurnMessages[^1].ShouldBe("Ranger"); // 3ba5 names the visible monster after the monsters acted.
        session.TurnMessages.Count.ShouldBe(3);// "Attacked by", "Missed!" and the visible monster label.
    }

    [Fact]
    public void NavigateDungeon_GivenEqualBoundDamage_ShouldNotAdvanceActorsOrCompleteTheTurn()
    {
        // Arrange.
        byte[] record = DungeonDataFixture.Player();
        DungeonCombatFixture.Word(record, 0x18, 2);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);
        session.EnterDungeon();
        _ = DungeonDataFixture.MonsterAhead(session, Ranger, 10);
        session.Pass();
        session.Pass();
        int hitPoints = session.HitPoints;

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.StalledRoll);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 3);
        session.HitPoints.ShouldBe(hitPoints); // The ranger did not get a turn.
        session.TurnMessages.ShouldBeEmpty();
    }

    [Fact]
    public void NavigateDungeon_GivenACastKillSpellKillsAMonster_ShouldPrintDestroyedWithNoHitPrefix()
    {
        // Arrange.
        var session = DungeonKillSpellLineFixture.Arrange(KillSpell);

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldContain("Ranger destroyed!");
        session.TurnMessages.ShouldNotContain(line => line.StartsWith("Hit! ", StringComparison.Ordinal));
    }

    [Fact]
    public void NavigateDungeon_GivenACastNonKillSpellKillsAMonster_ShouldPrintHitAndKilled()
    {
        // Arrange. One hit point left, so any Magic Missile damage kills.
        var session = DungeonKillSpellLineFixture.Arrange(MagicMissile);

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldContain("Hit! Ranger killed!");
    }

    [Theory]
    [InlineData(DungeonCommand.TurnLeft, OutDirection.East, DungeonCommandResult.FaceLadder)]
    [InlineData(DungeonCommand.TurnRight, OutDirection.West, DungeonCommandResult.FaceLadder)]
    [InlineData(DungeonCommand.TurnAround, OutDirection.North, DungeonCommandResult.Exited)]
    public void NavigateDungeon_GivenObservedDosTurns_ShouldRequireNorthSouthForExit(
        DungeonCommand turn,
        OutDirection facing,
        DungeonCommandResult climb)
    {
        // Arrange.
        var session = StartDosVector();

        // Act.
        session.EnterDungeon();
        uint enteredTurns = session.Turns;
        var entered = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        session.NavigateDungeon(turn);
        uint turnedTurns = session.Turns;
        var turned = session.DungeonFacing;
        var climbed = session.NavigateDungeon(DungeonCommand.Climb);

        // Assert.
        entered.ShouldBe((1, (1, 1), OutDirection.South));
        enteredTurns.ShouldBe(101u);
        turned.ShouldBe(facing);
        turnedTurns.ShouldBe(102u);
        climbed.ShouldBe(climb);
        session.Turns.ShouldBe(103u);
        session.Zone.ShouldBe(climb == DungeonCommandResult.Exited ? OutZone.Overworld : OutZone.Dungeon);
        session.Position.ShouldBe((48, 11));
    }

    [Fact]
    public void NavigateDungeon_GivenObservedDosWallToTheNorth_ShouldBlockButTakeATurn()
    {
        // Arrange.
        var session = StartDosVector();
        session.EnterDungeon();
        session.NavigateDungeon(DungeonCommand.TurnAround);

        // Act.
        var step = session.NavigateDungeon(DungeonCommand.Forward);

        // Assert.
        step.ShouldBe(DungeonCommandResult.Blocked);
        session.DungeonPosition.ShouldBe((1, 1));
        session.DungeonFacing.ShouldBe(OutDirection.North);
        session.Turns.ShouldBe(103u);
    }

    [Fact]
    public void NavigateDungeon_GivenTheDos49SearchVector_ShouldRevealADoorWithoutMoving()
    {
        // Arrange. The original observation pins terrain and command timing, not dungeon contents.
        var session = StartDosVector();
        session.EnterDungeon();
        session.NavigateDungeon(DungeonCommand.Forward);
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.NavigateDungeon(DungeonCommand.Forward);
        session.NavigateDungeon(DungeonCommand.Forward);
        var before = (session.DungeonPosition, session.DungeonFacing, session.Turns);

        // Act.
        var found = session.NavigateDungeon(DungeonCommand.Search);

        // Assert.
        before.ShouldBe(((3, 2), OutDirection.East, 105u));
        found.ShouldBe(DungeonCommandResult.FoundDoor);
        session.DungeonPosition.ShouldBe((3, 2));
        session.DungeonFacing.ShouldBe(OutDirection.East);
        session.Turns.ShouldBe(106u);
    }

    [Fact]
    public void NavigateDungeon_GivenASearchAndARoundTrip_ShouldRegenerateTheFloorAndChargeEachCommand()
    {
        // Arrange. The monsters of the first floor are removed so that they cannot stand on the route.
        var session = DungeonNavigationFixture.Start(
            record: null,
            DungeonDataFixture.ClockAt(130));

        // Act.
        var entered = session.EnterDungeon();
        _ = DungeonDataFixture.ClearMonsters(session);
        var initial = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        var noSearch = session.NavigateDungeon(DungeonCommand.Search);
        var left = session.NavigateDungeon(DungeonCommand.TurnLeft);
        var needsFacing = session.NavigateDungeon(DungeonCommand.Climb);
        var blocked = session.NavigateDungeon(DungeonCommand.Forward);
        var found = session.NavigateDungeon(DungeonCommand.Search);
        var moved = session.NavigateDungeon(DungeonCommand.Forward);
        var noLadder = session.NavigateDungeon(DungeonCommand.Climb);
        session.NavigateDungeon(DungeonCommand.Forward);
        session.NavigateDungeon(DungeonCommand.TurnRight);
        for (int i = 0; i < 6; i++)
        {
            session.NavigateDungeon(DungeonCommand.Forward);
        }

        var down = session.NavigateDungeon(DungeonCommand.Climb);
        var next = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        var up = session.NavigateDungeon(DungeonCommand.Climb);
        var returned = (session.DungeonFloor, session.DungeonPosition, session.DungeonFacing);
        _ = DungeonDataFixture.ClearMonsters(session); // The regenerated floor brings new monsters.
        var about = session.NavigateDungeon(DungeonCommand.TurnAround);
        for (int i = 0; i < 6; i++)
        {
            session.NavigateDungeon(DungeonCommand.Forward);
        }

        session.NavigateDungeon(DungeonCommand.TurnLeft);
        var blockedAgain = session.NavigateDungeon(DungeonCommand.Forward);
        var pass = session.NavigateDungeon(DungeonCommand.Pass);

        // Assert.
        entered.ShouldBe(new DungeonEnterResult.Entered("The Unholy Hole"));
        initial.ShouldBe((1, (1, 1), OutDirection.South));
        noSearch.ShouldBe(DungeonCommandResult.FoundNothing);
        left.ShouldBe(DungeonCommandResult.Turned);
        needsFacing.ShouldBe(DungeonCommandResult.FaceLadder);
        blocked.ShouldBe(DungeonCommandResult.Blocked);
        found.ShouldBe(DungeonCommandResult.FoundDoor);
        moved.ShouldBe(DungeonCommandResult.Moved);
        noLadder.ShouldBe(DungeonCommandResult.NoLadder);
        down.ShouldBe(DungeonCommandResult.Descended);
        next.ShouldBe((2, (3, 7), OutDirection.South));
        up.ShouldBe(DungeonCommandResult.Ascended);
        returned.ShouldBe((1, (3, 7), OutDirection.South));
        about.ShouldBe(DungeonCommandResult.Turned);
        blockedAgain.ShouldBe(DungeonCommandResult.Blocked);
        pass.ShouldBe(DungeonCommandResult.Passed);
        session.DungeonFacing.ShouldBe(OutDirection.West);
        session.DungeonPosition.ShouldBe((3, 1));
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 28);
        session.Food.ShouldBe(PlayerRecordFixture.Food);
    }

    [Fact]
    public void NavigateDungeon_GivenABlockedMoveWithSoundOn_ShouldQueueSoundZero()
    {
        // Arrange. Same observed DOS vector as the dungeon navigation tests: a wall lies north.
        byte[] record = PlayerRecordFixture.Create();
        OutSoundFixture.Word(record, 0x32, 0);
        OutSoundFixture.Word(record, 0x34, 48);
        OutSoundFixture.Word(record, 0x36, 11);
        OutSoundFixture.Word(record, 0x38, 1);
        OutSoundFixture.Word(record, 0xb8, 48);
        OutSoundFixture.Word(record, 0xba, 11);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        session.NavigateDungeon(DungeonCommand.TurnAround);
        session.TakeSounds();

        // Act.
        var step = session.NavigateDungeon(DungeonCommand.Forward);

        // Assert.
        step.ShouldBe(DungeonCommandResult.Blocked);
        session.TakeSounds().ShouldBe([0]);
    }

    [Fact]
    public void NavigateDungeon_GivenAnAttackWithARangelessWeapon_ShouldRefuseWithTheDosLineAndSoundOne()
    {
        // Arrange. 10c2: "Attack with " + the DS:2804 name + "?" and sound 1 when the weapon has no range; rope and
        // spikes (weapon 4) has a zero DS:26de range.
        var session = OutSoundFixture.StartDungeon(record => OutSoundFixture.Word(record, 0x2a, 4));
        session.TakeSounds();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.CannotAttack);
        session.AttackRefusal.ShouldBe(OutText.AttackWith + "rope" + OutText.Query);
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void NavigateDungeon_GivenASidewaysClimbOnALadder_ShouldPrintTheFaceLadderLineOnItsOwnRow()
    {
        // Arrange. 581a: "K-Limb", then DS:0cea on the next line, then sound 1.
        var session = OutSoundFixture.StartDungeon(_ => { });
        var run = session.ActiveDungeon.ShouldNotBeNull();
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderUp;
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.TakeSounds();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Climb);

        // Assert.
        result.ShouldBe(DungeonCommandResult.FaceLadder);
        session.TurnMessages.ShouldContain(OutText.FaceLadder);
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void NavigateDungeon_GivenSearchAndMovement_ShouldPrintTheDosCommandLines()
    {
        // Arrange.
        var session = OutVerbatimFixture.StartDungeon();

        // Act and assert. 564b prints DS:0c59; dungeon_search (5198) then DS:0c3a with DS:0c4a or DS:0220.
        var search = session.NavigateDungeon(DungeonCommand.Search);
        session.CommandLine.ShouldBe(OutText.Inform);
        session.TurnMessages.First().ShouldBe(OutText.ThouDostFindSpace + (search == DungeonCommandResult.FoundDoor ? OutText.SecretDoor : OutText.NoneLower));
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.CommandLine.ShouldBe(OutText.TurnLeft);
        session.NavigateDungeon(DungeonCommand.TurnRight);
        session.CommandLine.ShouldBe(OutText.TurnRight);
        session.NavigateDungeon(DungeonCommand.TurnAround);
        session.CommandLine.ShouldBe(OutText.TurnAround);
        session.NavigateDungeon(DungeonCommand.Pass);
        session.CommandLine.ShouldBe(OutText.PassWord);
        var forward = session.NavigateDungeon(DungeonCommand.Forward);
        session.CommandLine.ShouldBe(OutText.Forward + (forward == DungeonCommandResult.Blocked ? OutText.PathBlocked : ""));
    }

    [Fact]
    public void NavigateDungeon_GivenAnAttackOnNothing_ShouldPrintTheWeaponAndNothing()
    {
        // Arrange. The synthetic weapon table gives Hands a range of one.
        var session = OutVerbatimFixture.StartDungeon();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert. 0c52 ends "Attack with <weapon>" and prints DS:01e9 when no cell is in reach.
        result.ShouldBe(DungeonCommandResult.NoTarget);
        session.CommandLine.ShouldStartWith(OutText.AttackWith);
        session.TurnMessages.First().ShouldBe(OutText.Nothing);
    }

    [Fact]
    public void NavigateDungeon_GivenCastingBlink_ShouldPrintCastTheSpellAndTeleported()
    {
        // Arrange.
        var session = OutVerbatimFixture.StartDungeon(record =>
        {
            OutVerbatimFixture.Word(record, OutVerbatimFixture.ReadiedSpell, 7);
            OutVerbatimFixture.Word(record, OutVerbatimFixture.SpellsOwned + 2 * 7, 1);
        });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert. 19ff: DS:038e and the spell name, 13a8 the incantation; DS:02fe follows on its own line.
        result.ShouldBe(DungeonCommandResult.Teleported);
        session.CommandLine.ShouldStartWith(OutText.CastWord);
        session.TurnMessages.First().ShouldBe(OutText.Teleported);
    }

    [Fact]
    public void NavigateDungeon_GivenCastingWithoutCharges_ShouldPrintTheUsedUpLine()
    {
        // Arrange.
        var session = OutVerbatimFixture.StartDungeon(record => OutVerbatimFixture.Word(record, OutVerbatimFixture.ReadiedSpell, 7));

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert. 19ff: DS:0394 on its own line, with sound 6.
        result.ShouldBe(DungeonCommandResult.NoSpell);
        session.TurnMessages.First().ShouldBe(OutText.UsedUp);
    }
}
