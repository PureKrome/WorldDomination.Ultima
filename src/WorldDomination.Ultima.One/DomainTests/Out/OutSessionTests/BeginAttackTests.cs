using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutVerbatimFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.TownNpcFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// <para>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </para>
/// <para>OUT 2a73 runs town NPCs (zone 1) with the castle code. Synthetic layouts and actors only.</para>
/// </summary>
public sealed class BeginAttackTests
{
    [Fact]
    public void BeginAttack_GivenNothingAhead_ShouldPrintAttackWithTheWeaponAndMiss()
    {
        // Arrange.
        var session = OutVerbatimFixture.Start(OutVerbatimFixture.Player(0, owned: 0, ShortMonster, hits: 1, objects: 0));

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert. 10c2: DS:0228, the DS:2804 name and DS:0237, then 1072 prints the direction and 0cf3 DS:01f1.
        result.ShouldBe(OutAttackResult.NoTarget);
        session.CommandLine.ShouldBe(OutText.AttackWith + "hands" + OutText.ColonSpace + "East");
        session.TurnMessages.ShouldBe([OutText.Miss]);
    }

    [Fact]
    public void BeginAttack_GivenAnAdjacentKill_ShouldRequestSwingSoundSevenThenHitSoundTwo()
    {
        // Arrange. 0cf3 plays its sound argument (7 for the player) on the first projectile step, then 2 on the kill.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = OverworldSurvivalFixture.Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        session.TakeSounds().ShouldBe([7, 2]);
    }

    [Fact]
    public void BeginAttack_GivenNothingInReach_ShouldRequestOnlyTheSwingSound()
    {
        // Arrange.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        var session = OverworldSurvivalFixture.Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.NoTarget);
        session.TakeSounds().ShouldBe([7]);
    }

    [Theory]
    [InlineData(0, 0, 0, 16, 23)]
    [InlineData(1, 0, 0, 44, 25)]
    [InlineData(0, 19, 67, 16, 23)] // Ten columns away is outside the 19-column window.
    [InlineData(0, 25, 60, 16, 23)] // Pirate ship uses poll parity, not an RNG draw.
    [InlineData(0, 19, 60, 44, 25)]
    public void BeginAttack_GivenTheMainViewportPoll_ShouldDrawOnlyForVisibleRandomizedTiles(
        int emptyPolls,
        int extraTile,
        int extraX,
        int expectedCoins,
        int expectedExperience)
    {
        // Arrange.
        byte[] record = OverworldSurvivalFixture.Player();
        AddObject(record, 1, 19, 58, 22, 1);
        if (extraTile != 0)
        {
            AddObject(record, 2, extraTile, extraX, 22, 1);
        }

        var session = OverworldSurvivalFixture.Start(record);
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
    public void BeginAttack_GivenAnAttackTimeoutOrAWrongDirection_ShouldDrawDamageBeforeSpawnOnlyOnTimeout()
    {
        // Arrange.
        var woods = OverworldSurvivalFixture.Grass();
        woods.AsSpan().Fill(0x22);
        // Seed 0: spawn draw 78 before or 147 after the damage roll; rank 3 (experience 3000) spawns below 95.
        byte[] player = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(player, 0x26, 3000);
        var timeout = OverworldSurvivalFixture.Start(player, woods);
        var wrongDirection = OverworldSurvivalFixture.Start(player, woods);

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
        OverworldSurvivalFixture.Read(timeout.CaptureTransfer().Record.Bytes, 0xaa).ShouldBe(0);
        cancelled.ShouldBe(OutAttackResult.Cancelled);
        OverworldSurvivalFixture.Read(wrongDirection.CaptureTransfer().Record.Bytes, 0xaa).ShouldBe(1);
    }

    [Fact]
    public void BeginAttack_GivenAKillWithSoundOn_ShouldDrawTheProjectileThroughSoundsSevenAndTwo()
    {
        // Arrange. 0cf3 draws tile 0x32 on the target (a5b4) while sound 7 plays, again while sound 2 plays, then
        // redraws the terrain. play_sound blocks, so no key is taken until then.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = OverworldSurvivalFixture.Start(record);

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
        projectile.ShouldBe(Cell(OverworldSurvivalFixture.Start(ObjectView(0x32, 58)), 10, 4));
        ticks.ShouldBe(SoundTicks(7) + SoundTicks(2));
        session.IsAnimating.ShouldBeFalse();
        Cell(session, 10, 4).ShouldBe(Cell(OverworldSurvivalFixture.Start(OverworldSurvivalFixture.Player()), 10, 4));
    }

    [Fact]
    public void BeginAttack_GivenAKillOnTheOverworld_ShouldPrintTheKilledLineAndTheCoinBreakdown()
    {
        // Arrange. 0cf3 prints "Killed the <name>" inline, then 0761 continues the line for a short name.
        byte[] record = OverworldSurvivalFixture.Player();
        AddObject(record, 1, 37, 58, 22, 1);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        session.Coins.ShouldBe(16);
        session.TurnMessages.ShouldBe(
            [OutText.KilledThe + "Thief" + OutText.ShortExclaim + "6" + OutText.Copper, " 1" + OutText.Silver]);
    }

    [Fact]
    public void BeginAttack_GivenAKillWithSoundOn_ShouldPrintKilledTheNameOnlyWhileSoundTwoPlaysAndRedrawTheStatusAfterwards()
    {
        // Arrange. 0cf3 prints "Killed the <name>" inline after the first projectile step, holds the second one on sound 2, and
        // only then lets 0761 end the line and redraw the coins (bdb0) and experience (bd65).
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 37, 58, 22, 1);
        var session = OverworldSurvivalFixture.Start(record);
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
        killing[3].ShouldBe(OutText.KilledThe + "Thief");
        statusWhileKilling.ShouldBe(before);
        session.StatusValues.ShouldBe([session.HitPoints, session.Food, session.Experience, 16]);
        session.MessageRows[2].ShouldBe(" 1" + OutText.Silver);
    }

    [Fact]
    public void BeginAttack_GivenAWoundWithSoundOn_ShouldShowTheHitLineWhileSoundTwoPlays()
    {
        // Arrange. 0cf3 prints "Hit the <name>! nn damage" before play_sound(2) holds the projectile on the target.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 37, 58, 22, 100);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        session.BeginAttack(OutDirection.East);
        string[] flight = [.. session.MessageRows];
        Advance(session, SoundTicks(7));
        string[] wounding = [.. session.MessageRows];

        // Assert.
        flight[2].ShouldStartWith("Attack with "); // The command line, already ended by 1072.
        flight[3].ShouldBeEmpty();
        wounding[2].ShouldStartWith(OutText.HitThe + "Thief" + OutText.ShortExclaim);
        wounding[2].ShouldEndWith(OutText.DamageWord);
    }

    [Fact]
    public void BeginAttack_GivenAKillWithCoinsAtTheCap_ShouldLeaveTheKilledLineOpenForTheNextCommandToOverwrite()
    {
        // Arrange. 0761 prints nothing for a gain capped to 0 (the DS:018f terminator is inside if (param_1 != 0)); bd65 then puts
        // the cursor back at column 1 of row 24, so the next print overwrites the start of the open line.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x24, 9999);
        AddObject(record, 1, 37, 58, 22, 1);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        var result = session.BeginAttack(OutDirection.East);
        string[] killed = [.. session.MessageRows];
        session.Pass();

        // Assert.
        result.ShouldBe(OutAttackResult.Killed);
        session.Coins.ShouldBe(9999);
        killed[3].ShouldBe(OutText.KilledThe + "Thief");
        session.TurnMessages.ShouldBeEmpty();
        session.MessageRows[2].ShouldBe("Passed the Thief");
    }

    [Fact]
    public void BeginAttack_GivenAKillWithCoinsAtTheCapThenAnAttacker_ShouldPrintTheNameOverTheOpenLine()
    {
        // Arrange. The open "Killed the Thief" stays on row 24; the next attacker's a043 starts at column 1.
        byte[] record = OverworldSurvivalFixture.Player();
        OverworldSurvivalFixture.Word(record, 0x24, 9999);
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 37, 58, 22, 1);
        AddObject(record, 2, 37, 56, 22, 100);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        session.BeginAttack(OutDirection.East);
        Advance(session, SoundTicks(7) + SoundTicks(2));
        string[] rows = [.. session.MessageRows];

        // Assert. The 14 characters of the attacker's name and attack text cover the first 14 of the 16 left on the row.
        rows[3].ShouldBe("Thief" + OutText.Attacks + "ef");
    }

    [Fact]
    public void BeginAttack_GivenATownGuard_ShouldAlertTheTownAndReportTheGuardAttack()
    {
        // Arrange. The fixture guard at (20,17) is adjacent, so once alerted it attacks instead of moving.
        var session = TownNpcFixture.Start();
        Enter(session);

        // Act.
        var results = new List<OutAttackResult>();
        string[] messages = [];
        var sounds = new List<int>();
        session.TakeSounds();
        for (int i = 0; i < 20 && results.LastOrDefault() != OutAttackResult.Hit; i++)
        {
            results.Add(session.BeginAttack(OutDirection.East));
            sounds.AddRange(session.TakeSounds());
            messages = [.. session.TurnMessages];
        }

        // Assert. 0cf3 sends town attacks to 2b6d, not to the overworld object table.
        results.ShouldNotContain(OutAttackResult.NoTarget);
        results[^1].ShouldBe(OutAttackResult.Hit);
        sounds.Take(results.Count - 1).ShouldAllBe(sound => sound == 7); // Each missed swing: 2b6d sound 7 only.
        sounds.Skip(results.Count - 1).Take(2).ShouldBe([7, 2]); // The hit: sound 7, then sound 2.
        static string Escaped(string text) => System.Text.RegularExpressions.Regex.Escape(text);
        messages[0].ShouldMatch("^" + Escaped(OutText.HitCastle) + Escaped(OutText.GuardName) + @"[ \d]\d" + Escaped(OutText.DamageSuffix) + "$"); // 2b6d: DS:04e0, DS:04ec, a966 width 2, DS:01d8.
        messages[1].ShouldBe(OutText.AttackedByGuard);
        messages[2].ShouldMatch("^(" + Escaped(OutText.Missed) + "|" + Escaped(OutText.HitDots) + @"\d+" + Escaped(OutText.DamageSuffix) + ")$");
        messages.Length.ShouldBe(3);
    }

    [Fact]
    public void BeginAttack_GivenKillingATownBard_ShouldGiveNoKey()
    {
        // Arrange. Replace the fixture guard with a one-hit bard, walled in next to the player.
        var session = TownNpcFixture.Start();
        Enter(session, () => Actor(session, 14, Bard, 20, 17, 1));

        // Act.
        var result = OutAttackResult.Missed;
        var messages = new List<string>();
        for (int i = 0; i < 20 && result != OutAttackResult.Killed; i++)
        {
            result = session.BeginAttack(OutDirection.East);
            messages.AddRange(session.TurnMessages);
        }

        // Assert. 2b6d grants the key only for a jester in zone 2.
        result.ShouldBe(OutAttackResult.Killed);
        messages.ShouldNotContain(OutText.FoundKey);
    }

    [Fact]
    public void BeginAttack_GivenAnUnnamedActor_ShouldTakeTheDamagePathWithoutAName()
    {
        // Arrange. Tile 0x30 is not in the CS:2cae table; the actor has far more hits than any damage roll.
        var session = TownNpcFixture.Start();
        Enter(session, () => Actor(session, 14, Unnamed, 20, 17, 30000));

        // Act.
        var result = OutAttackResult.Missed;
        var sounds = new List<int>();
        session.TakeSounds();
        for (int i = 0; i < 40 && result != OutAttackResult.Hit; i++)
        {
            result = session.BeginAttack(OutDirection.East);
            sounds.AddRange(session.TakeSounds());
        }

        // Assert. 2c9f falls through to 2d4a: "Hit " without a name, sounds 7 then 2, the damage at width 2.
        result.ShouldBe(OutAttackResult.Hit);
        sounds.TakeLast(2).ShouldBe([7, 2]);
        session.TurnMessages[0].ShouldMatch("^" + System.Text.RegularExpressions.Regex.Escape(OutText.HitCastle)
            + @"[ \d]\d" + System.Text.RegularExpressions.Regex.Escape(OutText.DamageSuffix) + "$");
    }

    [Fact]
    public void BeginAttack_GivenKillingAnUnnamedActor_ShouldGiveOneExperienceAndNoKey()
    {
        // Arrange.
        var session = TownNpcFixture.Start();
        Enter(session, () => Actor(session, 14, Unnamed, 20, 17, 1));
        int before = TownNpcFixture.Read(session.CaptureTransfer().Record.Bytes, 0x26);

        // Act.
        var result = OutAttackResult.Missed;
        for (int i = 0; i < 40 && result != OutAttackResult.Killed; i++)
        {
            result = session.BeginAttack(OutDirection.East);
        }

        // Assert. 2d6b "Killed!" (DS:052b) inline after "Hit "; +1 experience (3a9e), no guard bonus, no key.
        result.ShouldBe(OutAttackResult.Killed);
        session.TurnMessages[0].ShouldBe(OutText.HitCastle + OutText.KilledBang);
        session.TurnMessages.ShouldNotContain(OutText.FoundKey);
        TownNpcFixture.Read(session.CaptureTransfer().Record.Bytes, 0x26).ShouldBe(before + 1);
        Pixel(session, 20, 17).ShouldNotBe((byte)(Unnamed % 16));
    }

    [Fact]
    public void BeginAttack_GivenAScanOfRangeThree_ShouldStopAtTheFirstActorEvenWhenUnnamed()
    {
        // Arrange. Bow and arrows (weapon 7) has range 3 at DS:26de; an unnamed actor stands in front of a king.
        byte[] player = InteriorDataFixture.Player(Location);
        TownNpcFixture.Word(player, Weapons + 2 * BowAndArrows, 1);
        TownNpcFixture.Word(player, ReadiedWeapon, BowAndArrows);
        var session = TownNpcFixture.Start(player);
        Enter(session, () =>
        {
            Actor(session, 13, King, 21, 17, 30000);
            Actor(session, 14, Unnamed, 20, 17, 1);
        });

        // Act.
        var result = OutAttackResult.Missed;
        for (int i = 0; i < 40 && result != OutAttackResult.Killed; i++)
        {
            result = session.BeginAttack(OutDirection.East);
        }

        // Assert. 2c49: any actor ends the scan, so the unnamed actor is struck and the king behind it is not.
        result.ShouldBe(OutAttackResult.Killed);
        session.TurnMessages[0].ShouldBe(OutText.HitCastle + OutText.KilledBang);
    }
}
