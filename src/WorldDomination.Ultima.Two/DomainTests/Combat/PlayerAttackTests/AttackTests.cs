using static WorldDomination.Ultima.Two.DomainTests.Combat.PlayerAttackTests.CombatFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Combat.PlayerAttackTests;

public sealed class AttackTests
{
    [Fact]
    public void Attack_GivenNobodyThere_ShouldMiss()
    {
        var state = StartWorld(new WorldFixture());

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom());

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
    }

    [Fact]
    public void Attack_GivenAgilityIsTooLow_ShouldMiss()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x10;
        Place(state, 5, 21, 20, 0x30, 0x40);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0xff));

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
        state.Monsters[Health, 5].ShouldBe((byte)0x40);
    }

    [Fact]
    public void Attack_GivenAHit_ShouldSubtractWeaponAndStrengthOverFour()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2b] = 2;
        Place(state, 5, 21, 20, 0x30, 0x40);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        // (2 * 8 + 0x10) / 4 = 8.
        state.Monsters[Health, 5].ShouldBe((byte)0x38);
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.MonsterHit, 5, 0x30)]);
    }

    [Fact]
    public void Attack_GivenAMonsterInSlotZero_ShouldNeverFindItAndEveryAttackMisses()
    {
        // Arrange: bugs row 27, the slot search stops at slot 1; agility 0x50 and a random 0 would hit anything it found.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        Place(state, 0, 21, 20, 0x3c, 0x40);

        // Act.
        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        // Assert.
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
        state.Monsters[Health, 0].ShouldBe((byte)0x40);
    }

    [Fact]
    public void Attack_GivenAMonsterInSlotZeroWithTheFix_ShouldTakeTheHit()
    {
        // Arrange.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2b] = 2;
        Place(state, 0, 21, 20, 0x3c, 0x40);

        // Act.
        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0), new OriginalBugs { FixAttackSlotZero = true });

        // Assert: (2 * 8 + 0x10) / 4 = 8.
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.MonsterHit, 0, 0x3c)]);
        state.Monsters[Health, 0].ShouldBe((byte)0x38);
    }

    [Fact]
    public void Attack_GivenAMonsterInSlotZeroWithTheFix_ShouldKillIt()
    {
        // Arrange.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        Place(state, 0, 21, 20, 0x3c, 0x03);

        // Act.
        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0, 0), new OriginalBugs { FixAttackSlotZero = true });

        // Assert.
        state.Monsters[Tile, 0].ShouldBe((byte)0);
    }

    [Fact]
    public void Attack_GivenNobodyThereWithTheFix_ShouldStillMiss()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        Place(state, 0, 30, 30, 0x3c, 0x40);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0), new OriginalBugs { FixAttackSlotZero = true });

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
    }

    [Fact]
    public void Attack_GivenAWeaponByteWithTheThirdDoublingCarry_ShouldAddOneBeforeTheShift()
    {
        // Arrange: weapon 0x20 doubles to 0x80 on the second add and carries out of the third (2bfb-2c04), then ADC adds the carry.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x13;
        state.PlayerBytes[0x2b] = 0x20;
        Place(state, 5, 21, 20, 0x30, 0x40);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        // (0x00 + 0x13 + 1) >> 2 = 5.
        state.Monsters[Health, 5].ShouldBe((byte)0x3b);
    }

    [Fact]
    public void Attack_GivenHealthEqualToDamage_ShouldLeaveTheMonsterAliveAtZero()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        Place(state, 5, 21, 20, 0x30, 0x04);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        state.Monsters[Tile, 5].ShouldBe((byte)0x30);
        state.Monsters[Health, 5].ShouldBe((byte)0);
    }

    [Fact]
    public void Attack_GivenAKill_ShouldClearTheSlotAndPayGoldAndExperience()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x22] = 0x04;
        Place(state, 5, 21, 20, 0x30, 0x03);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0, 0));

        state.Monsters[Tile, 5].ShouldBe((byte)0);
        state.Map.TileAt(21, 20).ShouldBe((byte)0x08);
        state.PlayerBytes[0x23].ShouldBe((byte)0x01);
        state.PlayerBytes[0x21].ShouldBe((byte)0x01);
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.MonsterKilled, 5, 0x30, 1, 1)]);
    }

    // Bugs row 18: ADC; DAA drops the carry out of the pair, so a full counter wraps (faithful, no switch).
    [Fact]
    public void Attack_GivenAKillWithFullCounters_ShouldWrapKeysGoldAndExperience()
    {
        // Arrange: keys 99, gold 9999 and experience 9999.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2f] = 0x99;
        state.PlayerBytes.AsSpan(0x20, 4).Fill(0x99);
        Place(state, 5, 21, 20, 0x60, 0x03);

        // Act: a kill that pays 1 gold and 1 experience.
        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0, 0));

        // Assert: the key monster adds two keys.
        state.PlayerBytes[0x2f].ShouldBe((byte)0x01);
        state.PlayerBytes.AsSpan(0x20, 4).ToArray().ShouldBe([0x00, 0x00, 0x00, 0x00]);
    }

    [Theory]
    [InlineData(0xfc, 0x30)] // Tool.
    [InlineData(0xfc, 0xa3)] // Item.
    [InlineData(0xf0, 0xa5)] // Helm.
    [InlineData(0xf0, 0x2e)] // Torches.
    [InlineData(0xf8, 0xa2)] // Wand or staff.
    public void Attack_GivenAKillWithAFullCounter_ShouldWrapItToZero(int tile, int offset)
    {
        // Arrange.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[offset] = 0x99;
        Place(state, 5, 21, 20, (byte)tile, 0x03);

        // The draws after the hit: the thief's tool roll succeeds and it finds item 3; the torch monster's helm roll succeeds and it pays one torch;
        // the magic monster drops item 2.
        byte[] randoms = tile switch
        {
            0xfc => [0x00, 0x00, 0x03, 0x00, 0x00],
            0xf0 => [0x00, 0x00, 0x00, 0x00, 0x00],
            _ => [0x00, 0x01, 0x00, 0x00]
        };

        // Act.
        PlayerAttack.Attack(state, Direction.East, new FixedRandom(randoms));

        // Assert.
        state.PlayerBytes[offset].ShouldBe((byte)0x00);
    }

    [Fact]
    public void Attack_GivenTheKeyMonsterIsKilled_ShouldAddTwoKeys()
    {
        var state = KillOne(0x60, 0, 0);

        state.PlayerBytes[0x2f].ShouldBe((byte)0x02);
    }

    [Fact]
    public void Attack_GivenTheThiefMonsterIsKilled_ShouldMaybeDropAToolAndAnItem()
    {
        // Draws after the hit roll: tool chance 0 (below 0x40), item 3, gold 0, experience 0.
        var state = KillOne(0xfc, 0x00, 0x03, 0, 0);

        state.PlayerBytes[0x30].ShouldBe((byte)0x01);
        state.PlayerBytes[0xa0 + 3].ShouldBe((byte)0x01);
    }

    [Fact]
    public void Attack_GivenTheThiefMonsterIsKilledWithItemRollZero_ShouldDropNoItem()
    {
        var state = KillOne(0xfc, 0xff, 0x00, 0, 0);

        state.PlayerBytes[0x30].ShouldBe((byte)0);
        state.PlayerBytes[0xa0].ShouldBe((byte)0);
    }

    [Fact]
    public void Attack_GivenTheTorchMonsterIsKilled_ShouldAddTorchesAndMaybeDropAnItem()
    {
        // Draws: item chance 0, torch roll 2 (+3), gold, experience.
        var fixture = new WorldFixture();
        var state = StartWorld(fixture);
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2e] = 0x08;
        Place(state, 5, 21, 20, 0xf0, 0x03);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0x00, 0x02, 0, 0));

        state.PlayerBytes[0xa0 + 5].ShouldBe((byte)0x01);
        state.PlayerBytes[0x2e].ShouldBe((byte)0x11);
    }

    [Theory]
    [InlineData(0x00, 1)]
    [InlineData(0x01, 2)]
    public void Attack_GivenTheMagicMonsterIsKilled_ShouldAddOneWandOrStaff(int roll, int item)
    {
        var state = KillOne(0xf8, (byte)roll, 0, 0);

        state.PlayerBytes[0xa0 + item].ShouldBe((byte)0x01);
    }

    [Fact]
    public void Attack_GivenTheAvatarIsParalysed_ShouldBeRefused()
    {
        var state = StartWorld(new WorldFixture());
        state.AttackBlockTimer = 2;

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom());

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.AttackRefused)]);
    }

    [Fact]
    public void Attack_GivenMinaxSurvives_ShouldJumpToTheTransposedCellAndStopActing()
    {
        var state = StartTown(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.X = 20;
        state.Y = 30;
        Place(state, 5, 21, 30, 0x40, 0x80);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        state.Monsters[X, 5].ShouldBe((byte)30);
        state.Monsters[Y, 5].ShouldBe((byte)21);
        state.Monsters[Mode, 5].ShouldBe((byte)0x84);
        state.Map.TileAt(30, 21).ShouldBe((byte)0x40);
        state.Monsters[Mode, 0].ShouldBe((byte)1);
    }
}
