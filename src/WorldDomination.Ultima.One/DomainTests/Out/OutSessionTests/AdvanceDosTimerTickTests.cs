using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutCastFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>OUT cmd_cast (19ff) outside dungeons: prayer (1769) and the outdoor Magic Missile and Kill (18fc).</summary>
public sealed class AdvanceDosTimerTickTests
{
    [Fact]
    public void AdvanceDosTimerTick_GivenACastTimeout_ShouldDrawTheRollsButShootNothing()
    {
        // Arrange.
        byte[] record = OutCastFixture.Player(3, owned: 2);
        OutCastFixture.Word(record, Class, Cleric);
        OutCastFixture.AddObject(record, 1, Monster, 58, 22, 5);
        var session = OutCastFixture.Start(record);
        session.BeginCast();

        // Act.
        for (int i = 0; i < 3 * 1500; i++)
        {
            session.AdvanceDosTimerTick();
        }

        // Assert. b9b9 returns zero after 1,500 empty polls; 0cf3 has no zero direction, so the monster is untouched.
        session.IsAiming.ShouldBeFalse();
        session.IsCasting.ShouldBeFalse();
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
        Owned(session, 3).ShouldBe(1);
        OutCastFixture.Read(session.CaptureTransfer().Record.Bytes, ObjectCount).ShouldBe(1);
    }

    [Fact]
    public void AdvanceDosTimerTick_GivenEmptyInput_ShouldCountPollsAndResetThemOnSpace()
    {
        // Arrange.
        var session = OverworldSurvivalFixture.Start(OverworldSurvivalFixture.Player());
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
    public void AdvanceDosTimerTick_GivenStarvation_ShouldBlockSaveThenRestoreVerifiedVitalsAndLocation()
    {
        // Arrange.
        byte[] record = OverworldSurvivalFixture.Player(vehicle: 1);
        OverworldSurvivalFixture.Word(record, 0x28, 1);
        OverworldSurvivalFixture.Word(record, 0x24, 45);
        OverworldSurvivalFixture.Word(record, 0x98, 2);
        OverworldSurvivalFixture.Word(record, 0x62, 3);
        OverworldSurvivalFixture.AddObject(record, 1, 48, 57, 24, 10); // Not scheduled, but removed by death's continent sweep.
        var session = OverworldSurvivalFixture.Start(record);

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
        OverworldSurvivalFixture.Read(bytes, 0x30).ShouldBe(0);
        OverworldSurvivalFixture.Read(bytes, 0x98).ShouldBe(1);
        OverworldSurvivalFixture.Read(bytes, 0x62).ShouldBe(0);
        OverworldSurvivalFixture.Read(bytes, 0xaa).ShouldBe(0);
    }

    [Fact]
    public void AdvanceDosTimerTick_GivenStarvation_ShouldWaitEightyTicksThenOneTickPerHitPointAndFoodStep()
    {
        // Arrange. c47c: ac2b(80) at 1000:c4f2, then 99 loops of bc8f and ac2b(1) at 1000:c516, then 99 loops of
        // bcfa and ac2b(1) at 1000:c559.
        byte[] record = OverworldSurvivalFixture.Player(vehicle: 1);
        OverworldSurvivalFixture.Word(record, 0x28, 1);
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        var session = OverworldSurvivalFixture.Start(record);
        session.Pass();
        session.Pass();
        session.Pass();

        // Act.
        Advance(session, 79);
        var beforeWait = (session.HitPoints, session.Food, session.IsDead);
        Advance(session, 1);
        var afterWait = (session.HitPoints, session.Food);
        Advance(session, 98);
        var lastHitPointStep = (session.HitPoints, session.Food);
        Advance(session, 1);
        var firstFoodStep = (session.HitPoints, session.Food);
        Advance(session, 98);
        var lastFoodStep = (session.HitPoints, session.Food, session.IsDead);
        Advance(session, 1);

        // Assert.
        beforeWait.ShouldBe((0, 0, true));
        afterWait.ShouldBe((1, 0));
        lastHitPointStep.ShouldBe((99, 0));
        firstFoodStep.ShouldBe((99, 1));
        lastFoodStep.ShouldBe((99, 99, true));
        session.IsDead.ShouldBeFalse();
    }

    [Fact]
    public void AdvanceDosTimerTick_GivenStarvation_ShouldBlankTheViewAndShowDosDeathLinesAndSounds()
    {
        // Arrange. Same starvation vector as above, with sound on. The DS:1a14 skull starts on row 0 with word 1
        // 0x003f, so screen x 154 to 159 are its first pixels.
        byte[] record = OverworldSurvivalFixture.Player(vehicle: 1);
        OverworldSurvivalFixture.Word(record, 0x28, 1);
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        var session = OverworldSurvivalFixture.Start(record);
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
        int row = (31 - 8) * OutSession.ViewWidth + 128 - 8;
        view.AsSpan(row, 26).ToArray().ShouldAllBe(pixel => pixel == 0);
        view.AsSpan(row + 26, 6).ToArray().ShouldAllBe(pixel => pixel == 15);
        view[row + 32].ShouldBe((byte)15); // Word 2 is 0xfc00.
        view.Count(pixel => pixel != 0).ShouldBe(SkullPixels);
        deathSounds.ShouldBe([2, 2, 2]);
        atDeath.ShouldBe(["QA Walker" + OutText.ThouArtDead]);
        beforePause.ShouldBe(atDeath);
        afterPause.ShouldBe(["QA Walker" + OutText.ThouArtDead, OutText.Resurrection]);
        session.IsDead.ShouldBeFalse();
        recoverySounds.ShouldBe([5]);
        session.TurnMessages.ShouldBe(afterPause); // Left on screen until the next command.
    }
}
