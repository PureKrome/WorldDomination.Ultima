using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class MondainTests
{
    private static readonly OutHandoff Handoff = new(VideoAdapter.Ega, 2);

    [Fact]
    public void Start_BoardedSnapshot_LossReturnsToOriginalOutSession()
    {
        // Arrange.
        byte[] player = InteriorDataFixture.Player(39, 39);
        Word(player, 0x16, 1);
        for (int gem = 0; gem < 4; gem++)
        {
            Word(player, 0x4c + 2 * gem, -1);
        }

        Word(player, 0xaa, 1);
        Word(player, 0xc4, 18);
        Word(player, 0xc6, 2);
        Word(player, 0xc8, 39);
        Word(player, 0xca, 39);
        var map = new byte[OutMap.FileSize];
        Array.Fill(map, (byte)0x11);
        var outlook = OutSession.Start(
            Handoff,
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "MAP.BIN" => map,
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        var arena = Build(Fixture(
            new(0, 4),
            new(18, 8),
            800));

        // Act.
        bool boarded = outlook.Interact('B');
        var departure = outlook.PendingMondainDeparture.ShouldNotBeNull();
        var finale = MondainSession.Start(
            departure,
            arena,
            High);
        var command = finale.Move(OutDirection.West);
        var loss = finale.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        outlook.ResumeFromTransfer(loss.Outlook);

        // Assert.
        boarded.ShouldBeTrue();
        command.ShouldBe(MondainAction.Burned);
        loss.Outlook.Handoff.ShouldBe(Handoff);
        ReadWord(departure.Record, 0x30).ShouldBe((short)7);
        ReadWord(departure.Record, 0xaa).ShouldBe((short)0);
        ReadWord(departure.Record, 0x16).ShouldBe((short)1);
        outlook.IsDead.ShouldBeTrue();
        outlook.PendingMondainDeparture.ShouldBeNull();
    }

    [Theory]
    [InlineData(-1, 800)]
    [InlineData(400, -1)]
    public void Pass_DeathWords_ReturnsOnlyLossWithOpaqueRecord(int health, int food)
    {
        // Arrange.
        byte[] player = Player(health, food);
        player[0x333] = 0xa9;
        player[0xaf] = 0x7c;
        Word(player, 0x4c, 3);
        var departure = new OutTransfer(Handoff, new PlayerRecord(player));
        var encounter = MondainSession.Start(
            departure,
            Build(Fixture(
                new(4, 4),
                new(18, 8),
                800)),
            High);
        var expected = (byte[])player.Clone();
        Word(expected, 0x16, 0);
        Word(expected, 0x28, 0);

        // Act.
        var action = encounter.Pass();
        var outcome = encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        var after = encounter.Get();

        // Assert.
        action.ShouldBe(MondainAction.Passed);
        after.ShouldBe(MondainAction.Ignored);
        outcome.Outlook.Handoff.ShouldBe(Handoff);
        outcome.Outlook.Record.Bytes.ToArray().ShouldBe(expected);
        departure.Record.Bytes.ToArray().ShouldBe(player);
    }

    [Fact]
    public void Move_ArenaCellsAndBoss_UpdatesFloorBlocksWallsAndBurns()
    {
        // Arrange.
        var exe = Fixture(
            new(1, 3),
            new(2, 3),
            800);
        Tile(exe, new(1, 2), 1);
        var encounter = Start(exe, Player(101, 800));

        // Act.
        var wall = encounter.Move(OutDirection.North);
        var boss = encounter.Move(OutDirection.East);
        var move = encounter.Move(OutDirection.West);
        var edge = encounter.Move(OutDirection.West);

        // Assert.
        wall.ShouldBe(MondainAction.Blocked);
        boss.ShouldBe(MondainAction.Burned);
        move.ShouldBe(MondainAction.Moved);
        edge.ShouldBe(MondainAction.Burned);
        encounter.Player.ShouldBe(new(0, 3));
        encounter.TileAt(new(1, 3)).ShouldBe((byte)0);
        encounter.TileAt(new(0, 3)).ShouldBe((byte)20);
        encounter.Health.ShouldBe(82);
        encounter.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Get_DiagonalProximity_ChargesTruncatedCostOnce()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(12, 3),
                new(18, 8),
                800),
            Player(101, 800));

        // Act.
        var outOfReach = encounter.Get();
        encounter.Move(OutDirection.East);
        bool activatedByMovement = encounter.IsActive;
        var got = encounter.Get();
        var again = encounter.Get();

        // Assert.
        outOfReach.ShouldBe(MondainAction.NoGem);
        activatedByMovement.ShouldBeTrue();
        got.ShouldBe(MondainAction.GemDestroyed);
        again.ShouldBe(MondainAction.NoGem);
        encounter.TileAt(new(14, 4)).ShouldBe((byte)0);
        encounter.Health.ShouldBe(26);
        encounter.GemDestroyed.ShouldBeTrue();
        encounter.Outcome.ShouldBeNull();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Attack_GemAndCollapseInEitherOrder_VictoryHasNoTransfer(bool gemFirst)
    {
        // Arrange.
        var exe = Fixture(
            new(13, 3),
            new(11, 3),
            20);
        Tile(exe, new(10, 3), 1);
        Tile(exe, new(11, 4), 1);
        var encounter = Start(exe, Player(100, 800));

        // Act.
        var first = gemFirst ? encounter.Get() : encounter.Attack(OutDirection.West);
        var interimOutcome = encounter.Outcome;
        var second = gemFirst ? encounter.Attack(OutDirection.West) : encounter.Get();

        // Assert.
        first.ShouldBe(gemFirst ? MondainAction.GemDestroyed : MondainAction.Hit);
        second.ShouldBe(gemFirst ? MondainAction.Hit : MondainAction.GemDestroyed);
        interimOutcome.ShouldBeNull();
        encounter.Health.ShouldBe(25);
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Victory>();
        encounter.Pass().ShouldBe(MondainAction.Ignored);
    }

    [Fact]
    public void Attack_IntactGem_CollapsesThenRegeneratesAtDispatchBoundaries()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(13, 3),
                new(11, 3),
                41), // The bow hits for 51, leaving -10 as before.
            Player(100, 800));

        // Act.
        var action = encounter.Attack(OutDirection.West);
        var collapsed = encounter.Form;
        int recovered = encounter.BossHealth;
        encounter.Pass();

        // Assert.
        action.ShouldBe(MondainAction.Hit);
        collapsed.ShouldBe(MondainForm.Collapsed);
        recovered.ShouldBe(15);
        encounter.Form.ShouldBe(MondainForm.Fleeing);
        encounter.Outcome.ShouldBeNull();
    }

    [Fact]
    public void Get_CollapsedBossAndEmptyFood_ProcessesVictoryBeforeLoss()
    {
        // Arrange.
        var exe = Fixture(
            new(13, 3),
            new(11, 3),
            -10);
        exe.Form = MondainForm.Collapsed;
        var encounter = Start(exe, Player(100, 0));

        // Act.
        var action = encounter.Get();

        // Assert.
        action.ShouldBe(MondainAction.GemDestroyed);
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Victory>();
    }

    [Theory]
    [InlineData(0, 100, MondainAction.Missed)]
    [InlineData(1, 1, MondainAction.Hit)]
    [InlineData(2, 1, MondainAction.Hit)]
    public void Attack_TraceAndRoll_UsesTileTwoAndWeaponHitChance(
        int intermediate,
        int hitRoll,
        MondainAction expected)
    {
        // Arrange.
        var exe = Fixture(
            new(4, 4),
            new(7, 4),
            800);
        Tile(exe, new(5, 4), (byte)intermediate);
        byte[] player = Player(100, 800);
        Word(player, 0x1a, 0);
        var encounter = Start(
            exe,
            player,
            (_, high) => high == 100 ? hitRoll : high);

        // Act.
        var action = encounter.Attack(OutDirection.East);

        // Assert.
        action.ShouldBe(expected);
        encounter.BossHealth.ShouldBe(expected == MondainAction.Hit ? 749 : 800);
    }

    [Theory]
    [InlineData(0, -1, -1, MondainAction.SpellFailed)]
    [InlineData(1, 2, 1, MondainAction.SpellFailed)]
    [InlineData(3, 1, 0, MondainAction.SpellFailed)]
    [InlineData(10, 0, 0, MondainAction.Unstocked)]
    public void Cast_FailureOrCancellation_ConsumesOnlyStockedNonzeroSpell(
        int spell,
        int stock,
        int remaining,
        MondainAction expected)
    {
        // Arrange.
        byte[] player = Player(100, 0);
        Word(player, 0x2c, spell);
        int offset = 0x80 + spell * 2;
        Word(player, offset, stock);
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            player);

        // Act.
        var action = encounter.Cast();
        var loss = encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();

        // Assert.
        action.ShouldBe(expected);
        ReadWord(loss.Outlook.Record, offset).ShouldBe((short)remaining);
    }

    [Fact]
    public void Cast_ReadiedSpells_TraceMissileAndStrengthenBossWithKill()
    {
        // Arrange.
        byte[] player = Player(100, 800);
        Word(player, 0x12, 1);
        Word(player, 0x22, 30);
        Word(player, 0x86, 1);
        Word(player, 0x94, 1);
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            player);

        // Act.
        var selectedMissile = encounter.ReadySpell(3);
        var missile = encounter.Cast(OutDirection.East);
        int afterMissile = encounter.BossHealth;
        var selectedExhausted = encounter.ReadySpell(3);
        var selectedKill = encounter.ReadySpell(10);
        var kill = encounter.Cast();

        // Assert.
        selectedMissile.ShouldBe(MondainAction.Readied);
        missile.ShouldBe(MondainAction.Hit);
        afterMissile.ShouldBe(770);
        selectedExhausted.ShouldBe(MondainAction.Cancelled);
        selectedKill.ShouldBe(MondainAction.Readied);
        kill.ShouldBe(MondainAction.SpellSucceeded);
        encounter.BossHealth.ShouldBe(1540);
        encounter.IsActive.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, 100, MondainAction.SpellSucceeded)]
    [InlineData(100, 0, MondainAction.SpellFailed)]
    [InlineData(0, 41, MondainAction.SpellSucceeded)]
    [InlineData(0, 39, MondainAction.SpellFailed)]
    public void Cast_SpellSuccessRoll_ComparesWithIntelligencePlusA0(
        int wisdom,
        int intelligence,
        MondainAction expected)
    {
        // Arrange. 0618 compares roll(1..249) with the word at DS:207a (Intelligence) + 0xa0.
        byte[] player = Player(100, 800);
        Word(player, 0x20, wisdom);
        Word(player, 0x22, intelligence);
        Word(player, 0x2c, 7);
        Word(player, 0x8e, 1);
        var calls = new List<(int Low, int High)>();
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 5),
                800),
            player,
            (low, high) =>
            {
                calls.Add((low, high));
                return high == 249 ? 200 : high == 255 ? 3 : high;
            });

        // Act.
        var action = encounter.Cast();

        // Assert.
        action.ShouldBe(expected);
        calls[0].ShouldBe((1, 200));
        calls[1].ShouldBe((1, 249));
    }

    [Fact]
    public void Cast_Missile_RollsDamageOnIntelligenceInDosDrawOrder()
    {
        // Arrange. 0a7a rolls roll(2..[207a]); Wisdom must not matter.
        byte[] player = Player(100, 800);
        Word(player, 0x12, 1);
        Word(player, 0x20, 5);
        Word(player, 0x22, 30);
        Word(player, 0x2c, 3);
        Word(player, 0x86, 1);
        var calls = new List<(int Low, int High)>();
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            player,
            (low, high) =>
            {
                calls.Add((low, high));
                return high;
            });

        // Act.
        var action = encounter.Cast(OutDirection.East);

        // Assert. 1477 animates the standing boss first, then spell check, damage, hit chance and the dormant roll of 186f.
        action.ShouldBe(MondainAction.Hit);
        encounter.BossHealth.ShouldBe(770);
        calls.ShouldBe([(1, 200), (1, 249), (2, 30), (1, 100), (1, 200)]);
    }

    [Theory]
    [InlineData(300, 100)]
    [InlineData(240, 93)]
    public void Pass_ActiveBossCast_ResistsWithWisdomPlusHalfIntelligence(
        int resistRoll,
        int expectedHealth)
    {
        // Arrange. 16e0 tests roll(1..255) < (0xc3 - (Wisdom + Intelligence / 2)) * 2 = 250; Charisma is unused.
        byte[] player = Player(100, 800);
        Word(player, 0x1e, 0);
        Word(player, 0x20, 20);
        Word(player, 0x22, 100);
        var executable = Fixture(
            new(4, 4),
            new(7, 4),
            800);
        executable.Active = true;
        var rolls = new Queue<int>([150, 200, 100, 3, resistRoll, 7]);
        var encounter = Start(
            executable,
            player,
            (_, _) => rolls.Dequeue());

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Health.ShouldBe(expectedHealth);
        rolls.Count.ShouldBe(resistRoll < 250 ? 0 : 1);
    }

    [Theory]
    [InlineData(1, "You hear a strange chanting!")]
    [InlineData(16, "You hear a strange chanting!")]
    [InlineData(17, null)]
    [InlineData(200, null)]
    public void Pass_DormantBoss_RollsOnceAndPrintsTheChantingMessageBelow17(
        int roll,
        string? expected)
    {
        // Arrange. 186f: while DS:0246 is zero, roll(1..200) < 0x11 prints the string at DS:05df.
        var executable = Fixture(
            new(4, 4),
            new(7, 4),
            800);
        var calls = new List<(int Low, int High)>();
        var encounter = Start(
            executable,
            Player(100, 800),
            (low, high) =>
            {
                calls.Add((low, high));
                return roll;
            });

        // Act.
        encounter.Pass();
        string? first = encounter.Messages.Count > 1 ? encounter.Messages[^1] : null;
        encounter.Pass();

        // Assert.
        first.ShouldBe(expected);
        // Each command polls 1477 (boss frame) and then 186f rolls once.
        calls.ShouldBe([(1, 200), (1, 200), (1, 200), (1, 200)]);
    }

    [Fact]
    public void Cast_ArenaSpells_ChangesOnlyTheTargetedBlocksAndRelocatesPlayer()
    {
        // Arrange.
        byte[] player = Player(100, 800);
        Word(player, 0x12, 1);
        Word(player, 0x90, 1);
        Word(player, 0x92, 1);
        Word(player, 0x8e, 1);
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 5),
                800),
            player,
            static (_, high) => high == 255 ? 3 : high);

        // Act.
        encounter.ReadySpell(8);
        var created = encounter.Cast(OutDirection.East);
        byte block = encounter.TileAt(new(5, 4));
        encounter.ReadySpell(9);
        var destroyed = encounter.Cast(OutDirection.East);
        encounter.ReadySpell(7);
        var blinked = encounter.Cast();

        // Assert.
        created.ShouldBe(MondainAction.SpellSucceeded);
        block.ShouldBe((byte)5);
        destroyed.ShouldBe(MondainAction.SpellSucceeded);
        encounter.TileAt(new(5, 4)).ShouldBe((byte)0);
        blinked.ShouldBe(MondainAction.SpellSucceeded);
        encounter.Player.ShouldBe(new(3, 3));
        encounter.TileAt(new(4, 4)).ShouldBe((byte)0);
        encounter.TileAt(new(3, 3)).ShouldBe((byte)20);
    }

    [Fact]
    public void Attack_CancelledDirection_StillActivatesAdjacentEnemyDamage()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(7, 4),
                new(8, 4),
                800),
            Player(100, 800));

        // Act.
        var action = encounter.Attack(null);

        // Assert.
        action.ShouldBe(MondainAction.Cancelled);
        encounter.IsActive.ShouldBeTrue();
        encounter.Health.ShouldBe(77);
        encounter.BossHealth.ShouldBe(800);
    }

    [Fact]
    public void Attack_SpawnedHazard_IsRemovedOnSeventhPoll()
    {
        // Arrange.
        var rolls = new Queue<int>([150, 35, 1, 1, 2, 2, 255, 150, 150, 150, 150, 150, 150, 150]);
        var encounter = Start(
            Fixture(
                new(10, 5),
                new(18, 8),
                800),
            Player(100, 800),
            (_, _) => rolls.Dequeue());
        var hazard = new MondainPosition(2, 4);

        // Act.
        encounter.Attack(null);
        byte spawned = encounter.TileAt(hazard);
        for (int poll = 0; poll < 6; poll++)
        {
            encounter.PollWithoutKey();
        }

        byte beforeExpiration = encounter.TileAt(hazard);
        encounter.PollWithoutKey();

        // Assert.
        spawned.ShouldBe((byte)14);
        beforeExpiration.ShouldBe((byte)14);
        encounter.TileAt(hazard).ShouldBe((byte)0);
        rolls.ShouldBeEmpty();
    }

    [Fact]
    public void PollWithoutKey_IdleLimit_DispatchesPassOnlyAt1500()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            Player(100, 0));

        // Act.
        bool early = Enumerable.Range(1, 1499).Any(_ => encounter.PollWithoutKey());
        bool onLimit = encounter.PollWithoutKey();

        // Assert.
        early.ShouldBeFalse();
        onLimit.ShouldBeTrue();
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        encounter.PollWithoutKey().ShouldBeFalse();
    }

    [Fact]
    public void DecodeEnding_PackedImage_UsesTheDs08bbMaskOrderAndRowWidth()
    {
        // Arrange. DS:08bb holds 80 40 20 10 08 04 02 01, so the most significant bit is the leftmost pixel.
        var packed = new byte[6720];
        packed[0] = 0x84;
        packed[40] = 1;

        // Act.
        var pixels = MondainArena.DecodeEnding(packed).ShouldNotBeNull();

        // Assert.
        pixels.Length.ShouldBe(320 * 168);
        pixels.AsSpan(0, 8).ToArray().ShouldBe(new byte[] { 1, 0, 0, 0, 0, 1, 0, 0 });
        pixels[327].ShouldBe((byte)1);
        pixels[319].ShouldBe((byte)0);
        MondainArena.DecodeEnding(packed.AsSpan(1)).ShouldBeNull();
    }

    [Fact]
    public void Original_PortedDataSegment_StartsTheEncounterAsDosDoes()
    {
        // Arrange and act. DS:0126, 012a, 012e, 0244 and 0246, and the grid at DS:0194.
        var arena = MondainArena.Original();
        var tiles = arena.CopyTiles();

        // Assert.
        arena.Player.ShouldBe(new(3, 4));
        arena.Boss.ShouldBe(new(15, 4));
        arena.BossHealth.ShouldBe((short)1000);
        arena.Form.ShouldBe(MondainForm.Standing);
        arena.Active.ShouldBeFalse();
        tiles.Length.ShouldBe(MondainArena.Width * MondainArena.Height);
        tiles[arena.Player.Index].ShouldBe(MondainArena.PlayerTile);
        tiles[MondainArena.GemPosition.Index].ShouldBe(MondainArena.Gem);
        tiles.Count(tile => tile == MondainArena.Block).ShouldBe(30);
        tiles.All(tile => tile <= MondainArena.PlayerTile).ShouldBeTrue();
        MondainArena.WeaponRange(7).ShouldBe(3);
        MondainArena.WeaponRange(4).ShouldBe(0);
    }

    [Fact]
    public void NameTables_PortedStrings_MatchTheDosTables()
    {
        // Arrange, act and assert. DS:0d72 and DS:0df8 weapons, 0f04 spells, 0f5c armour, 1dc8 directions.
        MondainArena.ItemName(MondainEquipment.Weapon, 1).ShouldBe("Dagger");
        MondainArena.ItemName(MondainEquipment.Weapon, 15).ShouldBe("Blaster");
        MondainArena.ItemName(MondainEquipment.Weapon, 16).ShouldBeNull();
        MondainArena.WeaponShortName(5).ShouldBe("sword");
        MondainArena.ItemName(MondainEquipment.Spell, 3).ShouldBe("Magic Missile");
        MondainArena.SpellName(7).ShouldBe("Blink");
        MondainArena.ItemName(MondainEquipment.Armour, 2).ShouldBe("Chain mail");
        MondainArena.DirectionName(1).ShouldBe("West");
        MondainArena.DirectionName(4).ShouldBe("South");
        MondainArena.DirectionName(0).ShouldBeNull();
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, 64, 3)]
    [InlineData(VideoAdapter.Ega, 128, 15)]
    [InlineData(VideoAdapter.Tandy, 128, 15)]
    public void Read_TileOverlay_PreservesDosLoadOrder(
        VideoAdapter adapter,
        int stride,
        int prefixPixel)
    {
        // Arrange. Mondain tile 0 is lit and the rest are blank; every map tile is lit.
        var mond = new byte[19 * stride];
        mond.AsSpan(0, stride).Fill(0xff);
        var tiles = new byte[52 * stride];
        tiles.AsSpan().Fill(0xff);

        // Act.
        var bank = MondainTiles.Read(
            adapter,
            mond,
            tiles).ShouldNotBeNull();

        // Assert. Map tiles 0-10 land in slots 10-20, then the 19 Mondain tiles cover slots 1-19.
        bank.Pixel(0, 0, 0).ShouldBe((byte)0);
        bank.Pixel(1, 0, 0).ShouldBe((byte)prefixPixel);
        bank.Pixel(10, 0, 0).ShouldBe((byte)0);
        bank.Pixel(19, 15, 15).ShouldBe((byte)0);
        bank.Pixel(20, 0, 0).ShouldBe((byte)prefixPixel);
        Should.Throw<ArgumentOutOfRangeException>(() => bank.Pixel(0xa80 / stride, 0, 0));

        MondainTiles.Read(adapter, mond.AsSpan(0, 19 * stride - 1), tiles).ShouldBeNull();
        MondainTiles.Read(adapter, mond, tiles.AsSpan(0, 11 * stride - 1)).ShouldBeNull();
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, "CGAMOND.BIN", 2624, "CGATILES.BIN", 704)]
    [InlineData(VideoAdapter.Ega, "EGAMOND.BIN", 2560, "EGATILES.BIN", 1408)]
    [InlineData(VideoAdapter.Tandy, "T1KMOND.BIN", 2560, "T1KTILES.BIN", 1408)]
    public void Load_SelectedAdapter_ReadsOnlyBoundedFinaleAssets(
        VideoAdapter adapter,
        string mondainName,
        int mondainLength,
        string tilesName,
        int tilesLength)
    {
        // Arrange.
        var reads = new List<(string, int)>();

        // Act.
        var bundle = MondainAssets.Load(adapter, (name, limit) =>
        {
            reads.Add((name, limit));
            return new byte[limit];
        });
        byte[] player = Player(100, 100);
        Word(player, 0x2c, 3);
        Word(player, 0x86, 1);
        var session = MondainSession.StartAt(
            new(new(adapter, 2), new PlayerRecord(player)),
            bundle.Arena,
            DateTimeOffset.UnixEpoch);

        // Assert. MONDAIN.EXE is never read.
        reads.ShouldBe([(tilesName, tilesLength), (mondainName, mondainLength), ("NIF.BIN", 6720)]);
        bundle.Ending.Length.ShouldBe(320 * 168);
        session.CastNeedsDirection.ShouldBeTrue();
        session.ReadyOption(MondainEquipment.Spell, 3).ShouldBe("Magic Missile");
        session.ReadyOption(MondainEquipment.Spell, 4).ShouldBeNull();
    }

    [Fact]
    public void Load_PaddedAssets_DecodesWithoutRequiringOriginalLengths()
    {
        // Arrange and act.
        var assets = MondainAssets.Load(VideoAdapter.Cga, (name, limit) =>
            Enumerable.Repeat(name == "NIF.BIN" ? (byte)0 : (byte)255, limit + 1).ToArray());

        // Assert.
        assets.Ending.Length.ShouldBe(320 * 168);
        assets.Ending.ContainsAnyExcept((byte)0).ShouldBeFalse();
        assets.Tiles.Pixel(20, 15, 15).ShouldBe((byte)3);
    }

    [Theory]
    [InlineData("CGAMOND.BIN")]
    [InlineData("CGATILES.BIN")]
    [InlineData("NIF.BIN")]
    public void Load_TruncatedFinaleAsset_IdentifiesFile(string truncated)
    {
        // Arrange and act.
        // DOS asks for more Mondain bytes than the file holds, so truncation is measured against the minimum.
        var minimum = MondainTiles.MinimumSizes(VideoAdapter.Cga);
        var error = Record.Exception(() => MondainAssets.Load(VideoAdapter.Cga, (name, size) =>
            new byte[name == truncated ? (name == "CGAMOND.BIN" ? minimum.Mondain : size) - 1 : size]));

        // Assert.
        error.ShouldBeOfType<InvalidDataException>().Message.ShouldContain(truncated);
    }

    [Fact]
    public void Next_RecordAndDosClockSeed_FoldsInclusiveRanges()
    {
        // Arrange.
        byte[] player = Player(100, 100);
        Word(player, 0x32, 0x1234);
        var localTime = new DateTimeOffset(2000, 1, 1, 12, 34, 56, 780, TimeSpan.Zero);

        // Act.
        ushort seed = MondainRandom.Seed(player, localTime);
        var random = new MondainRandom(seed);
        int first = random.Next(1, 200);
        int next = random.Next(1, 255);

        // Assert.
        seed.ShouldBe((ushort)(0x1234 + 2365));
        first.ShouldBe(42);
        next.ShouldBe(2);
    }

    internal static MondainSession Start(
        ArenaFixture fixture,
        byte[] player,
        Func<int, int, int>? roll = null) => MondainSession.Start(
        new(Handoff, new PlayerRecord(player)),
        Build(fixture),
        roll ?? High);

    internal static int High(int _, int maximum) => maximum;

    internal static MondainArena Build(ArenaFixture fixture) => fixture.Build();

    /// <summary>An arena with the player, boss and boss health placed by the test and an otherwise empty floor.</summary>
    internal static ArenaFixture Fixture(
        MondainPosition player,
        MondainPosition boss,
        int bossHealth)
    {
        var fixture = new ArenaFixture(player, boss, (short)bossHealth);
        Tile(fixture, player, MondainArena.PlayerTile);
        Tile(fixture, MondainArena.GemPosition, MondainArena.Gem);
        return fixture;
    }

    internal sealed class ArenaFixture(MondainPosition player, MondainPosition boss, short bossHealth)
    {
        internal byte[] Tiles { get; } = new byte[MondainArena.Width * MondainArena.Height];
        internal MondainForm Form { get; set; } = MondainForm.Standing;
        internal bool Active { get; set; }

        internal MondainArena Build() => new(player, boss, bossHealth, [.. Tiles], Form, Active);
    }

    internal static byte[] Player(int health, int food)
    {
        var player = new byte[PlayerRecord.Size];
        Word(player, 0x16, health);
        Word(player, 0x18, 30);
        Word(player, 0x1a, 99);
        Word(player, 0x28, food);
        Word(player, 0x2a, 7); // The bow, range 3 (DS:0cd2), so an attack reaches the fixture boss.
        Word(player, 0x30, 7);
        return player;
    }

    internal static void Tile(
        ArenaFixture fixture,
        MondainPosition p,
        byte tile) => fixture.Tiles[p.Index] = tile;

    private static short ReadWord(PlayerRecord record, int offset) => BinaryPrimitives.ReadInt16LittleEndian(record.Bytes[offset..]);

    internal static void Word(
        byte[] bytes,
        int offset,
        int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
