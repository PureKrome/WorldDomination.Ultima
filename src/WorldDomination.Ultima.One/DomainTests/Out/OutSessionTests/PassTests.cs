using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.TownNpcFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>OUT 2a73 runs town NPCs (zone 1) with the castle code. Synthetic layouts and actors only.</summary>
public sealed class PassTests
{
    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    public void Pass_GivenAReloadedSave_ShouldUseTheVehicleCounterNotTheSavedTurns(int vehicle, int cadence)
    {
        // Arrange.
        var record = Player(vehicle);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        for (int i = 0; i < cadence - 1; i++)
        {
            session.Pass().ShouldBeTrue();
        }

        int before = session.Food;
        var reloaded = OverworldSurvivalFixture.Start(session.CaptureTransfer().Record.Bytes.ToArray());
        session.Pass().ShouldBeTrue();
        reloaded.Pass().ShouldBeTrue();

        // Assert.
        before.ShouldBe(200);
        session.Food.ShouldBe(199);
        reloaded.Food.ShouldBe(200);
        session.Turns.ShouldBe(StartingTurns + (uint)cadence);
    }

    [Fact]
    public void Pass_GivenSpawnAndAttackVectors_ShouldRunSpawnBeforeActorsAndAttacksInReverse()
    {
        // Arrange.
        // Experience 3000 is rank 3: spawn chance 95 (DS:16cc) and type 7 has strength 6 (DS:3698).
        byte[] spawner = Player();
        OverworldSurvivalFixture.Word(spawner, 0x26, 3000);
        byte[] map = Grass();
        map[28 * 84 + 23] = 0x22;
        var spawning = OverworldSurvivalFixture.Start(spawner, map);
        byte[] record = Player();
        AddObject(record, 1, 37, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var fighting = OverworldSurvivalFixture.Start(record);

        // Act.
        spawning.Pass();
        var bytes = spawning.CaptureTransfer().Record.Bytes;
        fighting.Pass();

        // Assert.
        // Draws from seed zero: chance 78, discarded 7, type 7, offsets -11/+6,
        // then a successful move (roll 5) on the first horizontal axis preference.
        OverworldSurvivalFixture.Read(bytes, 0xaa).ShouldBe(1);
        OverworldSurvivalFixture.Read(bytes, FirstObject).ShouldBe(33);
        OverworldSurvivalFixture.Read(bytes, FirstObject + 2).ShouldBe(2);
        OverworldSurvivalFixture.Read(bytes, FirstObject + 4).ShouldBe(47);
        OverworldSurvivalFixture.Read(bytes, FirstObject + 6).ShouldBe(28);
        OverworldSurvivalFixture.Read(bytes, FirstObject + 8).ShouldBe(65); // 10 * 6 + rank 3 + 2.
        fighting.HitPoints.ShouldBe(148); // After the poll and spawn rolls, tile 25 misses and tile 37 deals 2.
    }

    [Fact]
    public void Pass_GivenAdjacentAttackers_ShouldReportEachAttackInDosOrderAndLayout()
    {
        // Arrange. Same vector as above: tile 25 (Pirate ship, a long name) misses, then tile 37 (Thief, short) deals 2.
        byte[] record = Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 37, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        session.Pass();

        // Assert.
        session.HitPoints.ShouldBe(148);
        session.TurnMessages.ShouldBe(
        [
            "Pirate ship" + OutText.Attacks,
            OutText.Missed,
            "Thief" + OutText.Attacks + OutText.HitBang,
            " 2" + OutText.DamageWord
        ]);
        session.TakeSounds().ShouldBe([3, 3, 2]); // 81fc: sound 3 per attack, sound 2 on the hit.
    }

    [Fact]
    public void Pass_GivenARangedAttackBlockedByAMountain_ShouldReportAMiss()
    {
        // Arrange. Tile 47 reaches three squares, but a mountain stops the ray before the player.
        byte[] record = Player();
        AddObject(record, 1, 47, 60, 22, 10);
        byte[] map = Grass();
        map[22 * 84 + 29] = 0x31; // Mountain at (58,22), between the attacker and (57,22); even X is the high nibble.
        var session = OverworldSurvivalFixture.Start(record, map);

        // Act.
        session.Pass();

        // Assert.
        session.HitPoints.ShouldBe(150);
        session.TurnMessages.ShouldBe(["Wandering warlock" + OutText.Attacks, OutText.Missed]); // Names of nine or more characters miss on a new line.
    }

    [Fact]
    public void Pass_GivenAdjacentAttackersWithSoundOn_ShouldDrawTheProjectileAndHoldItOnTheHit()
    {
        // Arrange. The attack vector of Pass_AdjacentAttackers_ReportsEachAttackInDosOrderAndLayout: the long archer
        // misses (sound 3 on its step), then tile 19 steps on sound 3 and lands on the player while sound 2 plays.
        byte[] record = Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        session.Pass();
        Advance(session, 2 * SoundTicks(3));
        var landed = Cell(session, 9, 4);
        int ticks = 2 * SoundTicks(3) + RunAnimation(session);

        // Assert.
        landed.ShouldBe(Cell(OverworldSurvivalFixture.Start(ObjectView(0x32, 58)), 10, 4));
        ticks.ShouldBe(2 * SoundTicks(3) + SoundTicks(2));
    }

    [Fact]
    public void Pass_GivenAnAttackerWithSoundOn_ShouldKeepTheAttackLineOpenAndRedrawTheHitPointsAfterTheHit()
    {
        // Arrange. The vector of Pass_AdjacentAttackers_ReportsEachAttackInDosOrderAndLayout: the pirate ship misses, then the thief hits.
        byte[] record = Player();
        OverworldSurvivalFixture.Word(record, 0x38, 1);
        AddObject(record, 1, 37, 58, 22, 10);
        AddObject(record, 2, 25, 57, 23, 10);
        var session = OverworldSurvivalFixture.Start(record);

        // Act.
        session.Pass();
        string[] archer = [.. session.MessageRows];
        Advance(session, SoundTicks(3));
        string[] thief = [.. session.MessageRows];
        Advance(session, SoundTicks(3));
        string[] landing = [.. session.MessageRows];
        int shownWhileLanding = session.StatusValues[0];
        int actualWhileLanding = session.HitPoints;
        RunAnimation(session);

        // Assert. a043 prints "<name> attacks!" before the first step; " Hit!" and the damage follow sound 2; bc8f comes last.
        archer[3].ShouldBe("Pirate ship" + OutText.Attacks);
        thief.Skip(1).ToArray().ShouldBe([archer[3], OutText.Missed, "Thief" + OutText.Attacks]);
        landing[3].ShouldBe("Thief" + OutText.Attacks);
        shownWhileLanding.ShouldBe(150);
        actualWhileLanding.ShouldBe(148);
        session.StatusValues[0].ShouldBe(148);
        session.MessageRows.Skip(1).ToArray().ShouldBe(["Thief" + OutText.Attacks + OutText.HitBang, " 2" + OutText.DamageWord, ""]);
    }

    [Fact]
    public void Pass_GivenATownBard_ShouldSkipTheEntryTurnThenWanderWithAStepSound()
    {
        // Arrange. Floor at (18,16) and (18,17), so the bard has somewhere to go.
        var session = TownNpcFixture.Start();

        // Act.
        Enter(session, () => Actor(session, 0, Bard, 18, 16, 10));
        byte afterEntry = Pixel(session, 18, 16);
        session.TakeSounds();
        int passes = 0;
        bool sawStep = false;
        while (Pixel(session, 18, 16) == Bard % 16 && passes++ < 50)
        {
            session.Pass();
            sawStep |= session.TakeSounds().Contains(4);
        }

        // Assert.
        afterEntry.ShouldBe((byte)(Bard % 16)); // 2a73 skips NPCs on the entry turn.
        passes.ShouldBeLessThan(50);
        sawStep.ShouldBeTrue();
        session.Zone.ShouldBe(OutZone.Town);
    }

    [Fact]
    public void Pass_GivenATownBardNextToThePlayer_ShouldStealAndSingWithTownTexts()
    {
        // Arrange. The bard at (18,17) is walled in, so it can only bump the player at (19,17).
        byte[] player = InteriorDataFixture.Player(Location);
        TownNpcFixture.Word(player, 0x62, 40); // Forty daggers (weapon 1); the readied weapon stays at hands.
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[Layout * 38 * 18 + 18 * 18 + 16] = 0; // (18,16): wall.
        var session = TownNpcFixture.Start(player, layouts);
        Enter(session, () => Actor(session, 0, Bard, 18, 17, 10));
        var messages = new List<string>();

        // Act.
        for (int i = 0; i < 300; i++)
        {
            session.Pass();
            messages.AddRange(session.TurnMessages);
        }

        int daggers = TownNpcFixture.Read(session.CaptureTransfer().Record.Bytes, 0x62);

        // Assert.
        daggers.ShouldBeLessThan(40);
        messages.ShouldContain(OutText.IoloStole);
        messages.ShouldContain(OutText.IoloSings);
        messages.ShouldAllBe(message => TownTexts.Contains(message));
        Pixel(session, 18, 17).ShouldBe((byte)(Bard % 16));
    }
}
