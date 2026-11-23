using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Sound;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OverworldSurvivalTests
{
    private const int Data = 0xd680;
    private const int FirstObject = 0xc4, ObjectStride = 16;
    private const int SeedAtFixtureMidnight = unchecked((ushort)-(0x1eb % 999));
    private const uint StartingTurns = PlayerRecordFixture.Turns;

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    public void Pass_AfterReload_UsesVehicleCounterNotSavedTurns(int vehicle, int cadence)
    {
        // Arrange.
        var record = Player(vehicle);
        var session = Start(record);

        // Act.
        for (int i = 0; i < cadence - 1; i++)
        {
            session.Pass().ShouldBeTrue();
        }

        int before = session.Food;
        var reloaded = Start(session.CaptureTransfer().Record.Bytes.ToArray());
        session.Pass().ShouldBeTrue();
        reloaded.Pass().ShouldBeTrue();

        // Assert.
        before.ShouldBe(200);
        session.Food.ShouldBe(199);
        reloaded.Food.ShouldBe(200);
        session.Turns.ShouldBe(StartingTurns + (uint)cadence);
    }

    [Fact]
    public void AdvanceDosTimerTick_EmptyInput_CountsPollsAndSpaceResetsThem()
    {
        // Arrange.
        var session = Start(Player());
        const int beforePass = 3 * 1500 - 1;

        // Act.
        Advance(session, beforePass);
        uint before = session.Turns;
        session.AdvanceDosTimerTick();
        uint after = session.Turns;
        session.PollWithoutKey();
        session.Pass().ShouldBeTrue();
        Advance(session, beforePass);

        // Assert.
        before.ShouldBe(StartingTurns);
        after.ShouldBe(StartingTurns + 1);
        session.Turns.ShouldBe(StartingTurns + 2);
        session.Food.ShouldBe(199);
    }

    [Fact]
    public void Move_EnemyTwoTilesAway_UsesCommittedPositionForSameTurnAttack()
    {
        // Arrange.
        byte[] record = Player();
        Word(record, 0x32, SeedAtFixtureMidnight + 1);
        AddObject(record, 1, 19, 59, 22, 10);
        byte[] map = Grass();
        map[21 * 84 + 28] = 0x13; // Mountain immediately north of (57,22).
        var session = Start(record, map);

        // Act.
        var blocked = session.Move(OutDirection.North);
        int beforeMove = session.HitPoints;
        var withFreshSeed = Start(record, map);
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
    public void Save_VisibleEnemy_RunsExactlyOneMainKeyPollBeforeActorTurn()
    {
        // Arrange.
        byte[] record = Player();
        Word(record, 0x32, SeedAtFixtureMidnight + 1);
        AddObject(record, 1, 19, 58, 22, 10);
        var session = Start(record);

        // Act.
        string? result = session.Save();

        // Assert.
        result.ShouldBe("Save writing is not available.");
        session.Turns.ShouldBe(StartingTurns + 1);
        session.HitPoints.ShouldBe(137); // Animation, spawn check, hit roll, then 13 damage.
    }

    [Fact]
    public void Pass_SpawnAndAttackVectors_RunsSpawnBeforeActorsAndAttacksInReverse()
    {
        // Arrange.
        byte[] data = Tables();
        Word(data, Data + 0x16cc, 79);
        Word(data, Data + 0x3698 + 2 * 7, 6);
        byte[] map = Grass();
        map[28 * 84 + 23] = 0x22;
        var spawning = Start(Player(), map, data);
        byte[] record = Player();
        AddObject(record, 1, 19, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var fighting = Start(record);

        // Act.
        spawning.Pass();
        var bytes = spawning.CaptureTransfer().Record.Bytes;
        fighting.Pass();

        // Assert.
        // Draws from seed zero: chance 78, discarded 7, type 7, offsets -11/+6,
        // then a successful move (roll 5) on the first horizontal axis preference.
        Read(bytes, 0xaa).ShouldBe(1);
        Read(bytes, FirstObject).ShouldBe(33);
        Read(bytes, FirstObject + 2).ShouldBe(2);
        Read(bytes, FirstObject + 4).ShouldBe(47);
        Read(bytes, FirstObject + 6).ShouldBe(28);
        Read(bytes, FirstObject + 8).ShouldBe(62);
        fighting.HitPoints.ShouldBe(148); // After the poll and spawn rolls, tile 25 misses and tile 19 deals 2.
    }

    [Fact]
    public void Pass_AdjacentAttackers_ReportsEachAttackInDosOrderAndLayout()
    {
        // Arrange. Same vector as above: tile 25 (long name) misses, then tile 19 (short name) deals 2.
        byte[] record = Player();
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var session = Start(record);

        // Act.
        session.Pass();

        // Assert.
        session.HitPoints.ShouldBe(148);
        session.TurnMessages.ShouldBe(
        [
            "QA long archer" + OutText.Attacks,
            OutText.Missed,
            "QA imp" + OutText.Attacks + OutText.HitBang,
            " 2" + OutText.DamageWord
        ]);
        session.TakeSounds().ShouldBe([3, 3, 2]); // 81fc: sound 3 per attack, sound 2 on the hit.
    }

    [Fact]
    public void Move_LongNamedAttackerHits_PutsHitOnTheDamageLine()
    {
        // Arrange. Same rolls as Move_EnemyTwoTilesAway, but tile 25's damage factor of 3 turns the hit into 6.
        byte[] record = Player();
        Word(record, 0x32, SeedAtFixtureMidnight + 1);
        AddObject(record, 1, 25, 59, 22, 10);
        var session = Start(record);

        // Act.
        session.Move(OutDirection.East);

        // Assert.
        session.HitPoints.ShouldBe(144);
        session.TurnMessages.ShouldBe(
            ["QA long archer" + OutText.Attacks, OutText.HitPrefix + " 6" + OutText.DamageWord]); // a966 pads to two digits.
    }

    [Fact]
    public void Pass_RangedAttackBlockedByMountain_ReportsAMiss()
    {
        // Arrange. Tile 47 reaches three squares, but a mountain stops the ray before the player.
        byte[] record = Player();
        AddObject(record, 1, 47, 60, 22, 10);
        byte[] map = Grass();
        map[22 * 84 + 29] = 0x31; // Mountain at (58,22), between the attacker and (57,22); even X is the high nibble.
        var session = Start(record, map);

        // Act.
        session.Pass();

        // Assert.
        session.HitPoints.ShouldBe(150);
        session.TurnMessages.ShouldBe(["QA imp" + OutText.Attacks + " " + OutText.Missed]);
    }

    [Fact]
    public void Move_NextCommand_ClearsThePreviousAttackMessages()
    {
        // Arrange.
        byte[] record = Player();
        AddObject(record, 1, 47, 60, 22, 10);
        byte[] map = Grass();
        map[22 * 84 + 29] = 0x31;
        var session = Start(record, map);
        session.Pass();
        _ = RunAnimation(session); // The attacker's ray (81fc) ends before the next key is taken.

        // Act.
        session.Move(OutDirection.West);

        // Assert. At four squares the attacker only chases.
        session.TurnMessages.ShouldBeEmpty();
    }

    [Fact]
    public void FinishAttack_AdjacentKill_RequestsSwingSoundSevenThenHitSoundTwo()
    {
        // Arrange. 0cf3 plays its sound argument (7 for the player) on the first projectile step, then 2 on the kill.
        byte[] record = Player();
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        session.TakeSounds().ShouldBe([7, 2]);
    }

    [Fact]
    public void BeginAttack_NothingInReach_RequestsOnlyTheSwingSound()
    {
        // Arrange.
        byte[] record = Player();
        Word(record, 0x38, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.NoTarget);
        session.TakeSounds().ShouldBe([7]);
    }

    [Fact]
    public void FinishAttack_AdjacentKill_DrawsCoinsBeforeXpAndLeavesStaleTail()
    {
        // Arrange.
        byte[] record = Player();
        AddObject(record, 1, 19, 58, 22, 1);
        AddObject(record, 2, 11, 59, 22, 0);
        record[FirstObject + ObjectStride + 15] = 0xa5;
        var session = Start(record);

        // Act.
        var aiming = session.BeginAttack();
        session.PollWithoutKey().ShouldBeFalse(); // This is the secondary loop, not af57.
        string? saveAtPrompt = session.Save();
        uint turnBeforeDirection = session.Turns;
        var result = session.FinishAttack(OutDirection.East);
        var bytes = session.CaptureTransfer().Record.Bytes;

        // Assert.
        aiming.ShouldBe(OutAttackResult.AwaitingDirection);
        saveAtPrompt.ShouldBe("Choose an attack direction first.");
        turnBeforeDirection.ShouldBe(StartingTurns);
        result.ShouldBe(OutAttackResult.Killed);
        session.Turns.ShouldBe(StartingTurns + 1);
        session.Coins.ShouldBe(16);
        session.Experience.ShouldBe(23);
        session.HitPoints.ShouldBe(150);
        Read(bytes, 0xaa).ShouldBe(1);
        bytes.Slice(FirstObject, ObjectStride).ToArray().ShouldBe(
            record.AsSpan(FirstObject + ObjectStride, ObjectStride).ToArray());
        bytes[FirstObject + ObjectStride + 15].ShouldBe((byte)0xa5);
    }

    [Theory]
    [InlineData(0, 0, 0, 16, 23)]
    [InlineData(1, 0, 0, 44, 25)]
    [InlineData(0, 19, 67, 16, 23)] // Ten columns away is outside the 19-column window.
    [InlineData(0, 25, 60, 16, 23)] // Pirate ship uses poll parity, not an RNG draw.
    [InlineData(0, 19, 60, 44, 25)]
    public void BeginAttack_MainViewportPoll_DrawsOnlyForVisibleRandomizedTiles(
        int emptyPolls,
        int extraTile,
        int extraX,
        int expectedCoins,
        int expectedExperience)
    {
        // Arrange.
        byte[] record = Player();
        AddObject(record, 1, 19, 58, 22, 1);
        if (extraTile != 0)
        {
            AddObject(record, 2, extraTile, extraX, 22, 1);
        }

        var session = Start(record);
        var pixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];

        // Act.
        session.DrawView(pixels);
        for (int i = 0; i < emptyPolls; i++)
        {
            session.PollWithoutKey().ShouldBeFalse();
        }

        session.DrawView(pixels);
        var result = session.BeginAttack(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        (session.Coins, session.Experience).ShouldBe((expectedCoins, expectedExperience));
        session.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void PollWithoutKey_AttackTimeout_DrawsDamageBeforeSpawnButWrongDirectionDoesNot()
    {
        // Arrange.
        var woods = Grass();
        woods.AsSpan().Fill(0x22);
        var data = Tables();
        Word(data, Data + 0x16cc, 100); // Seed 0: spawn draw 78 before or 147 after the damage roll.
        var timeout = Start(Player(), woods, data);
        var wrongDirection = Start(Player(), woods, data);

        // Act.
        timeout.BeginAttack();
        Advance(timeout, 3 * 1500 - 1);
        uint before = timeout.Turns;
        timeout.AdvanceDosTimerTick();
        wrongDirection.BeginAttack();
        var cancelled = wrongDirection.FinishAttack((OutDirection)'Q');

        // Assert.
        before.ShouldBe(StartingTurns);
        timeout.IsAiming.ShouldBeFalse();
        timeout.Turns.ShouldBe(StartingTurns + 1);
        Read(timeout.CaptureTransfer().Record.Bytes, 0xaa).ShouldBe(0);
        cancelled.ShouldBe(OutAttackResult.Cancelled);
        Read(wrongDirection.CaptureTransfer().Record.Bytes, 0xaa).ShouldBe(1);
    }

    [Theory]
    [InlineData(4, OutText.Cannons)]
    [InlineData(5, OutText.Lasers)]
    public void BeginFire_Vehicle_PromptsForDirectionAndTimeoutSpendsTheTurn(int vehicle, string prompt)
    {
        // Arrange. 53da prints DS:0bd0 plus DS:0bdc or DS:0be6, then 1072 waits like A)ttack.
        var session = Start(Player(vehicle));
        session.TakeSounds();

        // Act.
        var result = session.BeginFire();
        Advance(session, 3 * 1500);

        // Assert.
        result.ShouldBe(OutAttackResult.AwaitingDirection);
        session.FirePrompt.ShouldBe(OutText.FireWord + prompt);
        session.IsAiming.ShouldBeFalse();
        session.IsFiring.ShouldBeFalse();
        session.Turns.ShouldBe(StartingTurns + 1);
        session.TakeSounds().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(4, 60, OutAttackResult.Killed, new[] { 8, 2 })] // Range 3 reaches three squares.
    [InlineData(5, 61, OutAttackResult.NoTarget, new[] { 8 })]
    public void BeginFire_Vehicle_RaysThreeSquaresAndPlaysSoundEight(
        int vehicle,
        int monsterX,
        OutAttackResult expected,
        int[] sounds)
    {
        // Arrange. A hit needs random(1, 100) <= 80; the fixture seed passes it.
        byte[] record = Player(vehicle);
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, monsterX, 22, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginFire(OutDirection.East);

        // Assert.
        result.ShouldBe(expected);
        session.TakeSounds().ShouldBe(sounds);
        session.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void BeginFire_HitRollAboveEighty_MissesAndLeavesTheMonster()
    {
        // Arrange. Seed 3 draws the damage, then a hit roll above 80, which 0cf3 treats as a miss.
        byte[] record = Player(4);
        Word(record, 0x32, 3);
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginFire(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.Missed);
        session.TakeSounds().Take(1).ShouldBe([8]); // The monster's reply follows on sounds 3 and 2.
        Read(session.CaptureTransfer().Record.Bytes, 0xaa).ShouldBe(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(6)]
    public void BeginFire_NotAFrigateOrAircar_RefusesWithSoundOneAndSpendsTheTurn(int vehicle)
    {
        // Arrange.
        byte[] record = Player(vehicle);
        Word(record, 0x38, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginFire(OutDirection.East);

        // Assert. 53da prints DS:0bd0 + DS:0bd6 ("Fire what?") and plays sound 1.
        result.ShouldBe(OutAttackResult.CannotAttack);
        session.FireRefusal.ShouldBe(OutText.FireWord + OutText.FireWhat);
        session.IsAiming.ShouldBeFalse();
        session.TakeSounds().ShouldBe([1]);
        session.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void UnknownKey_PrintableFallback_SpendsOneTurnAndResetsIdleCounter()
    {
        // Arrange.
        var session = Start(Player());
        Advance(session, 3 * 1499);

        // Act.
        bool ignored = session.UnknownKey('\t') || session.UnknownKey('B');
        bool unknown = session.UnknownKey('?');
        bool nextPollPassed = session.PollWithoutKey();

        // Assert.
        ignored.ShouldBeFalse();
        unknown.ShouldBeTrue();
        nextPollPassed.ShouldBeFalse();
        session.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void Start_MalformedExecutableOrRuleTable_RejectsBeforePlay()
    {
        // Arrange.
        byte[] missingTables = Tables();
        Word(missingTables, Data + 0x368c, 0);
        byte[] missingName = Tables();
        Word(missingName, Data + 0x2ab8 + 2 * 14, 0xffff);

        // Act.
        var badHeader = Record.Exception(() => Start(Player(), tables: "MZ"u8.ToArray()));
        var badTable = Record.Exception(() => Start(Player(), tables: missingTables));
        var badName = Record.Exception(() => Start(Player(), tables: missingName));

        // Assert.
        badHeader.ShouldBeOfType<InvalidDataException>().Message.ShouldStartWith("OUT.EXE:");
        badTable.ShouldBeOfType<InvalidDataException>().Message.ShouldContain("unsupported overworld tables");
        badName.ShouldBeOfType<InvalidDataException>().Message.ShouldContain("unsupported overworld tables");
    }

    [Fact]
    public void Start_MissingExecutable_RejectsWithoutRuleDefaults()
    {
        // Arrange.
        byte[] record = Player();

        // Act.
        var failure = Record.Exception(() => OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "OUT.EXE" => throw new FileNotFoundException("OUT.EXE: file not found.", file),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock));

        // Assert.
        failure.ShouldBeOfType<FileNotFoundException>().FileName.ShouldBe("OUT.EXE");
    }

    [Fact]
    public void AdvanceDosTimerTick_Starvation_BlocksSaveThenRestoresVerifiedVitalsAndLocation()
    {
        // Arrange.
        byte[] record = Player(vehicle: 1);
        Word(record, 0x28, 1);
        Word(record, 0x24, 45);
        Word(record, 0x98, 2);
        Word(record, 0x62, 3);
        AddObject(record, 1, 48, 57, 24, 10); // Not scheduled, but removed by death's continent sweep.
        var session = Start(record);

        // Act.
        session.Pass();
        session.Pass();
        session.Pass();
        string? save = session.Save();
        uint deathTurn = session.Turns;
        var dead = (session.IsDead, session.HitPoints, session.Food, session.Coins);
        Advance(session, 277);
        bool notYet = session.IsDead;
        session.AdvanceDosTimerTick();
        var bytes = session.CaptureTransfer().Record.Bytes;

        // Assert.
        dead.ShouldBe((true, 0, 0, 0));
        save.ShouldBe("The death sequence is still in progress.");
        deathTurn.ShouldBe(StartingTurns + 3);
        notYet.ShouldBeTrue();
        session.IsDead.ShouldBeFalse();
        session.Turns.ShouldBe(deathTurn);
        (session.HitPoints, session.Food, session.Coins).ShouldBe((99, 99, 0));
        session.Position.ShouldBe((63, 13)); // After three spawn checks: random(3,23) returns 19 then 4.
        Read(bytes, 0x30).ShouldBe(0);
        Read(bytes, 0x98).ShouldBe(1);
        Read(bytes, 0x62).ShouldBe(0);
        Read(bytes, 0xaa).ShouldBe(0);
    }

    [Fact]
    public void AdvanceDosTimerTick_Starvation_BlanksViewAndShowsDosDeathLinesAndSounds()
    {
        // Arrange. Same starvation vector as above, with sound on and an invented two-pixel skull bitmap:
        // the first bit of row 0 and the last bit of row 94 (DS:1a14, four words per row).
        byte[] record = Player(vehicle: 1);
        Word(record, 0x28, 1);
        Word(record, 0x38, 1);
        byte[] tables = Tables();
        Word(tables, Data + 0x1a14, 0x8000);
        Word(tables, Data + 0x1a14 + 94 * 8 + 6, 0x0001);
        var session = Start(record, tables: tables);
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.Pass();
        session.Pass();
        session.TakeSounds();

        // Act.
        session.Pass();
        view.AsSpan().Fill(0xff);
        session.DrawView(view);
        var deathSounds = session.TakeSounds();
        string[] atDeath = [.. session.TurnMessages];
        Advance(session, 79);
        string[] beforePause = [.. session.TurnMessages];
        session.AdvanceDosTimerTick();
        string[] afterPause = [.. session.TurnMessages];
        Advance(session, 198);
        var recoverySounds = session.TakeSounds();

        // Assert.
        // c47c: a074(8,8,0x137,0x97,0) clears the whole view; ab9d draws from screen (128,31) in EGA colour 15.
        int first = (31 - 8) * OutSession.ViewWidth + 128 - 8;
        int last = (31 - 8 + 94) * OutSession.ViewWidth + 128 - 8 + 63;
        (view[first], view[last]).ShouldBe(((byte)15, (byte)15));
        view.Count(pixel => pixel != 0).ShouldBe(2);
        deathSounds.ShouldBe([2, 2, 2]);
        atDeath.ShouldBe(["QA Walker" + OutText.ThouArtDead]);
        beforePause.ShouldBe(atDeath);
        afterPause.ShouldBe(["QA Walker" + OutText.ThouArtDead, OutText.Resurrection]);
        session.IsDead.ShouldBeFalse();
        recoverySounds.ShouldBe([5]);
        session.TurnMessages.ShouldBe(afterPause); // Left on screen until the next command.
    }

    [Fact]
    public void BeginAttack_KillWithSoundOn_DrawsTheProjectileThroughSoundsSevenAndTwo()
    {
        // Arrange. 0cf3 draws tile 0x32 on the target (a5b4) while sound 7 plays, again while sound 2 plays, then
        // redraws the terrain. play_sound blocks, so no key is taken until then.
        byte[] record = Player();
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = Start(record);

        // Act.
        var result = session.BeginAttack(OutDirection.East);
        bool animating = session.IsAnimating;
        var refused = session.Move(OutDirection.West);
        var projectile = Cell(session, 10, 4);
        int ticks = RunAnimation(session);

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        animating.ShouldBeTrue();
        refused.ShouldBe(OutMoveResult.Unavailable);
        projectile.ShouldBe(Cell(Start(ObjectView(0x32, 58)), 10, 4));
        ticks.ShouldBe(SoundTicks(7) + SoundTicks(2));
        session.IsAnimating.ShouldBeFalse();
        Cell(session, 10, 4).ShouldBe(Cell(Start(Player()), 10, 4));
    }

    [Fact]
    public void BeginFire_NoTargetWithSoundOn_DrawsEachStepOfTheRay()
    {
        // Arrange. The aircar's range of three: sound 8 on the first step, ac2b(2) on the other two; nothing is hit.
        byte[] record = Player(5);
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 61, 22, 1);
        var session = Start(record);

        // Act.
        var result = session.BeginFire(OutDirection.East);
        Advance(session, SoundTicks(8));
        var secondStep = Cell(session, 11, 4);
        int ticks = SoundTicks(8) + RunAnimation(session);

        // Assert.
        result.ShouldBe(OutAttackResult.NoTarget);
        secondStep.ShouldBe(Cell(Start(ObjectView(0x32, 59, 5)), 11, 4));
        ticks.ShouldBe(SoundTicks(8) + 2 + 2);
    }

    [Fact]
    public void Pass_AdjacentAttackersWithSoundOn_DrawTheProjectileAndHoldItOnTheHit()
    {
        // Arrange. The attack vector of Pass_AdjacentAttackers_ReportsEachAttackInDosOrderAndLayout: the long archer
        // misses (sound 3 on its step), then the imp steps on sound 3 and lands on the player while sound 2 plays.
        byte[] record = Player();
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var session = Start(record);

        // Act.
        session.Pass();
        Advance(session, 2 * SoundTicks(3));
        var landed = Cell(session, 9, 4);
        int ticks = 2 * SoundTicks(3) + RunAnimation(session);

        // Assert.
        landed.ShouldBe(Cell(Start(ObjectView(0x32, 58)), 10, 4));
        ticks.ShouldBe(2 * SoundTicks(3) + SoundTicks(2));
    }

    [Fact]
    public void BeginAttack_KillOverworld_PrintsTheKilledLineAndTheCoinBreakdown()
    {
        // Arrange. 0cf3 prints "Killed the <name>" inline, then 0761 continues the line for a short name.
        byte[] record = Player();
        AddObject(record, 1, 19, 58, 22, 1);
        var session = Start(record);

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        session.Coins.ShouldBe(16);
        session.TurnMessages.ShouldBe(
            [OutText.KilledThe + "QA imp" + OutText.ShortExclaim + "6" + OutText.Copper, " 1" + OutText.Silver]);
    }

    [Fact]
    public void BeginAttack_KillWithSoundOn_PrintsKilledTheNameOnlyWhileSoundTwoPlaysAndRedrawsTheStatusAfterwards()
    {
        // Arrange. 0cf3 prints "Killed the <name>" inline after the first projectile step, holds the second one on sound 2, and
        // only then lets 0761 end the line and redraw the coins (bdb0) and experience (bd65).
        byte[] record = Player();
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = Start(record);
        int[] before = [.. session.StatusValues];

        // Act.
        session.BeginAttack(OutDirection.East);
        string[] flight = [.. session.MessageRows];
        Advance(session, SoundTicks(7));
        string[] killing = [.. session.MessageRows];
        int[] statusWhileKilling = [.. session.StatusValues];
        RunAnimation(session);

        // Assert.
        flight[3].ShouldBeEmpty();
        killing[3].ShouldBe(OutText.KilledThe + "QA imp");
        statusWhileKilling.ShouldBe(before);
        session.StatusValues.ShouldBe([session.HitPoints, session.Food, session.Experience, 16]);
        session.MessageRows[2].ShouldBe(" 1" + OutText.Silver);
    }

    [Fact]
    public void BeginAttack_WoundWithSoundOn_ShowsTheHitLineWhileSoundTwoPlays()
    {
        // Arrange. 0cf3 prints "Hit the <name>! nn damage" before play_sound(2) holds the projectile on the target.
        byte[] record = Player();
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 100);
        var session = Start(record);

        // Act.
        session.BeginAttack(OutDirection.East);
        string[] flight = [.. session.MessageRows];
        Advance(session, SoundTicks(7));
        string[] wounding = [.. session.MessageRows];

        // Assert.
        flight[2].ShouldStartWith("Attack with "); // The command line, already ended by 1072.
        flight[3].ShouldBeEmpty();
        wounding[2].ShouldStartWith(OutText.HitThe + "QA imp" + OutText.ShortExclaim);
        wounding[2].ShouldEndWith(OutText.DamageWord);
    }

    [Fact]
    public void Pass_AttackerWithSoundOn_KeepsTheAttackLineOpenAndRedrawsTheHitPointsAfterTheHit()
    {
        // Arrange. The vector of Pass_AdjacentAttackers_ReportsEachAttackInDosOrderAndLayout: the archer misses, then the imp hits.
        byte[] record = Player();
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var session = Start(record);

        // Act.
        session.Pass();
        string[] archer = [.. session.MessageRows];
        Advance(session, SoundTicks(3));
        string[] imp = [.. session.MessageRows];
        Advance(session, SoundTicks(3));
        string[] landing = [.. session.MessageRows];
        int shownWhileLanding = session.StatusValues[0];
        int actualWhileLanding = session.HitPoints;
        RunAnimation(session);

        // Assert. a043 prints "<name> attacks!" before the first step; " Hit!" and the damage follow sound 2; bc8f comes last.
        archer[3].ShouldBe("QA long archer" + OutText.Attacks);
        imp.Skip(1).ToArray().ShouldBe([archer[3], OutText.Missed, "QA imp" + OutText.Attacks]);
        landing[3].ShouldBe("QA imp" + OutText.Attacks);
        shownWhileLanding.ShouldBe(150);
        actualWhileLanding.ShouldBe(148);
        session.StatusValues[0].ShouldBe(148);
        session.MessageRows.Skip(1).ToArray().ShouldBe(["QA imp" + OutText.Attacks + OutText.HitBang, " 2" + OutText.DamageWord, ""]);
    }

    [Fact]
    public void BeginAttack_KillWithCoinsAtTheCap_LeavesTheKilledLineOpenForTheNextCommandToOverwrite()
    {
        // Arrange. 0761 prints nothing for a gain capped to 0 (the DS:018f terminator is inside if (param_1 != 0)); bd65 then puts
        // the cursor back at column 1 of row 24, so the next print overwrites the start of the open line.
        byte[] record = Player();
        Word(record, 0x24, 9999);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = Start(record);

        // Act.
        var result = session.BeginAttack(OutDirection.East);
        string[] killed = [.. session.MessageRows];
        session.Pass();

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        session.Coins.ShouldBe(9999);
        killed[3].ShouldBe(OutText.KilledThe + "QA imp");
        session.TurnMessages.ShouldBeEmpty();
        session.MessageRows[2].ShouldBe("Passed the QA imp");
    }

    [Fact]
    public void Pass_KillWithCoinsAtTheCapThenAttacker_PrintsTheNameOverTheOpenLine()
    {
        // Arrange. The open "Killed the QA imp" stays on row 24; the next attacker's a043 starts at column 1.
        byte[] record = Player();
        Word(record, 0x24, 9999);
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        AddObject(record, 2, 19, 56, 22, 100);
        var session = Start(record);

        // Act.
        session.BeginAttack(OutDirection.East);
        Advance(session, SoundTicks(7) + SoundTicks(2));
        string[] rows = [.. session.MessageRows];

        // Assert. The 15 characters of the attackers name and attack text cover the first 15 of the 17 left on the row.
        rows[3].ShouldBe("QA imp" + OutText.Attacks + "mp");
    }

    private static byte[] ObjectView(int tile, int x, int vehicle = 0)
    {
        byte[] record = Player(vehicle);
        AddObject(record, 1, tile, x, 22, 10);
        return record;
    }

    private static byte[] Cell(OutSession session, int column, int row)
    {
        byte[] pixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.DrawView(pixels);
        byte[] cell = new byte[16 * 16];
        for (int y = 0; y < 16; y++)
        {
            pixels.AsSpan((row * 16 + y) * OutSession.ViewWidth + column * 16, 16).CopyTo(cell.AsSpan(y * 16));
        }

        return cell;
    }

    // Ticks the animation to its end, counting them.
    private static int RunAnimation(OutSession session)
    {
        int ticks = 0;
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
            ticks++;
        }

        return ticks;
    }

    // play_sound blocks for the routine's length: the pulse loops at 4 microseconds, in 18.2 Hz timer ticks.
    private static int SoundTicks(int id) => (int)Math.Ceiling(
        OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds * 1_193_182.0 / 65_536);

    private static void Advance(OutSession session, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            session.AdvanceDosTimerTick();
        }
    }

    private static OutSession Start(byte[] record, byte[]? map = null, byte[]? tables = null) =>
        OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => map ?? Grass(),
                "OUT.EXE" => tables ?? Tables(),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    private static byte[] Player(int vehicle = 0)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0xaa, 0);
        Word(record, 0x18, 20);
        Word(record, 0x1a, 50);
        Word(record, 0x30, vehicle);
        Word(record, 0x32, SeedAtFixtureMidnight);
        Word(record, 0x34, 57);
        Word(record, 0x36, 22);
        Word(record, 0xb4, 10 + vehicle);
        Word(record, 0xb8, 57);
        Word(record, 0xba, 22);
        return record;
    }

    private static byte[] Tables()
    {
        byte[] data = DungeonDataFixture.Create();
        Word(data, Data + 0x26de, 1);
        Word(data, Data + 0x36e8, 100);
        Word(data, Data + 0x368c, 10);
        Word(data, Data + 0x368c + 2 * 3, 3);
        return data;
    }

    private static void AddObject(
        byte[] record,
        int index,
        int tile,
        int x,
        int y,
        int hits)
    {
        int offset = FirstObject + (index - 1) * ObjectStride;
        Word(record, 0xaa, index);
        Word(record, offset, tile);
        Word(record, offset + 4, x);
        Word(record, offset + 6, y);
        Word(record, offset + 8, hits);
    }

    private static byte[] Grass()
    {
        var map = new byte[13104];
        map.AsSpan().Fill(0x11);
        return map;
    }

    private static void Word(byte[] record, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), (ushort)value);

    private static int Read(ReadOnlySpan<byte> record, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(record[offset..]);
}
