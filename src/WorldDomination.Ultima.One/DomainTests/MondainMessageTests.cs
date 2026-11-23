using System.Text;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</summary>
public sealed class MondainMessageTests
{
    [Fact]
    public void Pass_PrintsPassAndScrollsTheMessageArea()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 4), 800);

        // Act.
        encounter.Pass();
        encounter.Pass();

        // Assert. 3c7c leaves the newest line on row 23 and the cursor on an empty row 24.
        encounter.Messages.ShouldBe(["Pass"]);
        encounter.Log.ShouldBe(["", "Pass", "Pass", ""]);
    }

    [Fact]
    public void Move_Floor_PrintsTheDirectionWord()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 4), 800);

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.Messages.ShouldBe(["West"]);
    }

    [Fact]
    public void Move_Wall_PrintsBlocked()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 4), 800, wall: new(3, 4));

        // Act.
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.Messages.ShouldBe(["Blocked!"]);
    }

    [Fact]
    public void Move_Boss_PrintsBurnedWithTheDamageNumber()
    {
        // Arrange. 0696 burns for Hits/10 (here 40), at least 1.
        var encounter = Begin(new(6, 4), new(7, 4), 800, health: 400);

        // Act.
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.Messages[0].ShouldBe("Burned! 40 damage!");
    }

    [Fact]
    public void Attack_Direction_PrintsTheEchoThenMissed()
    {
        // Arrange. Nothing in line with the west shot.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Attack(OutDirection.West);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Attack with bow: West", "Missed!"]);
    }

    [Fact]
    public void Attack_BossInLine_PrintsTheHitDamage()
    {
        // Arrange. The damage roll is roll(2, Strength + 3 x weapon) = roll(2, 51) = 51 for the bow and the hit roll 100 is within Agility + 50 = 149.
        var encounter = Begin(new(4, 4), new(6, 4), 800);

        // Act.
        encounter.Attack(OutDirection.East);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Attack with bow: East", "Hit Mondain! 51 damage!"]);
    }

    [Fact]
    public void Attack_NoDirection_PrintsNothing()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        var action = encounter.Attack(null);

        // Assert.
        action.ShouldBe(MondainAction.Cancelled);
        encounter.Messages[0].ShouldBe("Attack with bow: nothing");
    }

    [Fact]
    public void Attack_RangeZeroWeapon_PrintsTheQuestionMark()
    {
        // Arrange. Weapon 4 (rope) has range 0 at DS:0cd2.
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x2a, 4);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Attack(null);

        // Assert.
        encounter.Messages[0].ShouldBe("Attack with rope?");
    }

    [Fact]
    public void Get_NoGem_PrintsNothingHere()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Get();

        // Assert.
        encounter.Messages[0].ShouldBe("Get (Gem)..'tis nothing here!");
    }

    [Fact]
    public void Get_AdjacentGem_PrintsTheDamageAndDestruction()
    {
        // Arrange. Three quarters of 100 Hits.
        var encounter = Begin(new(13, 4), new(2, 2), 800);

        // Act.
        encounter.Get();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Get (Gem)... 75 damage!", "The Gem is DESTROYED!"]);
    }

    [Fact]
    public void Cast_Blink_PrintsTheNameThenDone()
    {
        // Arrange. The spell roll is roll(1,249) < Intelligence + 160, so the lowest roll succeeds.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(7), roll: (low, _) => low);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Blink", "Done."]);
    }

    [Fact]
    public void Cast_UnstockedSpell_PrintsUsedUp()
    {
        // Arrange.
        byte[] player = Caster(7);
        MondainTests.Word(player, 0x80 + 7 * 2, 0);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Blink", "You've used up that spell!"]);
    }

    [Fact]
    public void Cast_FailedRoll_PrintsFailed()
    {
        // Arrange. Intelligence 0 needs a roll below 160; the maximum roll is 249.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(7));

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Blink", "Failed!"]);
    }

    [Fact]
    public void Cast_Kill_PrintsTheIncantationAndDoublesBossHealth()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 4), 800, Caster(10, 1), roll: (low, _) => low);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(4).ShouldBe(
            ["Cast Kill", "\"INTERFICIO-NUNC!\"", "The spell doth seem", "to make him stronger!"]);
        encounter.BossHealth.ShouldBe(1600);
    }

    [Fact]
    public void Cast_CreateWithoutDirection_PrintsNothingAndNoFailure()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(8));

        // Act.
        var action = encounter.Cast(null);

        // Assert. 0b07 returns 1 here, so 0e56 prints no "Failed!".
        action.ShouldBe(MondainAction.Cancelled);
        encounter.Messages.ShouldBe(["Cast Create: nothing"]);
    }

    [Fact]
    public void Cast_MissileWithoutDirection_PrintsNothingThenFailed()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(3));

        // Act.
        encounter.Cast(null);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Magic Missile: nothing", "Failed!"]);
    }

    [Fact]
    public void Cast_Create_PrintsTheDirectionThenDone()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(8, 8), 800, Caster(8), roll: (low, _) => low);

        // Act.
        encounter.Cast(OutDirection.West);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Create: West", "Done."]);
    }

    [Theory]
    [InlineData(MondainRefusal.Board, "Board?")]
    [InlineData(MondainRefusal.Drop, "Drop?")]
    [InlineData(MondainRefusal.Enter, "Enter?")]
    [InlineData(MondainRefusal.Fire, "Fire?")]
    [InlineData(MondainRefusal.Hyperjump, "Hyperjump?")]
    [InlineData(MondainRefusal.Klimb, "Klimb?")]
    [InlineData(MondainRefusal.Open, "Open?")]
    [InlineData(MondainRefusal.Quit, "Quit...is not allowed!")]
    [InlineData(MondainRefusal.Unlock, "Unlock?")]
    [InlineData(MondainRefusal.View, "View?")]
    [InlineData(MondainRefusal.Xit, "Xit?")]
    public void Refuse_Command_PrintsItsRefusal(
        MondainRefusal refusal,
        string expected)
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        var action = encounter.Refuse(refusal);

        // Assert.
        action.ShouldBe(MondainAction.Refused);
        encounter.Messages[0].ShouldBe(expected);
    }

    [Theory]
    [InlineData(MondainRefusal.Steal, "Steal...he's watching,", "That would be foolish!")]
    [InlineData(MondainRefusal.Transact, "Transact...Mondain will", "not negotiate!")]
    public void Refuse_TwoLineCommand_PrintsBothLines(
        MondainRefusal refusal,
        string first,
        string second)
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Refuse(refusal);

        // Assert.
        encounter.Messages.Take(2).ShouldBe([first, second]);
    }

    [Fact]
    public void Refuse_Hyperjump_LightsTheGemSoApproachingItNoLongerWakesMondain()
    {
        // Arrange.
        var encounter = Begin(new(11, 4), new(2, 2), 800);

        // Act.
        encounter.Refuse(MondainRefusal.Hyperjump);
        encounter.Move(OutDirection.East);
        encounter.Move(OutDirection.East);

        // Assert. 0696 sets the active flag only while DS:0190 is zero.
        encounter.GemLit.ShouldBeTrue();
        encounter.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Move_NextToGem_WakesMondainOnceAndLightsTheGem()
    {
        // Arrange.
        var encounter = Begin(new(11, 4), new(2, 2), 800);

        // Act.
        encounter.Move(OutDirection.East);
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.GemLit.ShouldBeTrue();
        encounter.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Inform_GemIntact_PrintsTheCreatingHint()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Inform();

        // Assert.
        encounter.Messages.Take(3).ShouldBe(
            ["Inform and Search...it looks", "as if he is creating the evil", "gem!"]);
    }

    [Fact]
    public void Inform_GemDestroyed_PrintsTheDiminishedAura()
    {
        // Arrange.
        var encounter = Begin(new(13, 4), new(2, 2), 800);
        encounter.Get();

        // Act.
        encounter.Inform();

        // Assert.
        encounter.Messages.Take(4).ShouldBe(
            [
                "Inform and Search",
                "Mondain's magical aura doth",
                "seem substantially diminished",
                "in the absence of the gem."
            ]);
    }

    [Fact]
    public void Noise_TogglesTheRecordSoundFlag()
    {
        // Arrange.
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x38, 1);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Noise();
        string off = encounter.Messages[0];
        encounter.Noise();

        // Assert.
        off.ShouldBe("Noise off");
        encounter.Messages[0].ShouldBe("Noise on");
    }

    [Fact]
    public void Unrecognized_PrintsHuhAndTakesATurn()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        var action = encounter.Unrecognized();

        // Assert.
        action.ShouldBe(MondainAction.Unrecognized);
        encounter.Messages[0].ShouldBe("Huh?");
    }

    [Fact]
    public void Pass_BossBesideThePlayer_PrintsTheAttackAndTheHitNumber()
    {
        // Arrange. 1664: roll(1,255) <= (185 - 0 + 0) * 2 hits; damage is 100 / 32 + roll(1,20).
        var encounter = Begin(new(4, 4), new(5, 4), 800, active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Attacked by Mondain!", "Hit! 23 damage!"]);
        encounter.Health.ShouldBe(77);
    }

    [Fact]
    public void Pass_BossBesideThePlayerAndMisses_PrintsMissed()
    {
        // Arrange. The hit needs a roll of at most (185 - Stamina / 2 + armour * 8) * 2, which negative armour defeats.
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x2e, -30);
        var encounter = Begin(new(4, 4), new(5, 4), 800, player, active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Attacked by Mondain!", "Missed!"]);
        encounter.Health.ShouldBe(100);
    }

    [Theory]
    [InlineData(0, "magic missile!", "Hit! 100 damage!")]
    [InlineData(1, "mind blaster!", "Hit!  Stats are reduced!")]
    [InlineData(2, "psionic shock!", "Hit! 156 damage!")]
    public void Pass_BossCastsAtRange_PrintsTheSpellAndItsEffect(
        int spell,
        string name,
        string effect)
    {
        // Arrange. roll(1,238) % 3 picks the spell; the 1..255 reach roll is 1, every other roll its maximum.
        var encounter = Begin(
            new(4, 4),
            new(8, 4),
            800,
            roll: (low, high) => high == 238 ? 234 + spell : low == 1 && high == 255 ? 1 : high,
            active: true,
            health: 5000);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Mondain casts " + name, effect]);
    }

    [Fact]
    public void Pass_BossSpellFails_PrintsMissed()
    {
        // Arrange. Psionic shock needs a roll above 140; 1 misses.
        var encounter = Begin(
            new(4, 4),
            new(8, 4),
            800,
            roll: (low, high) => high == 238 ? 236 : low == 1 && high == 255 ? 1 : low,
            active: true);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Messages.ShouldBe(["Pass", "Mondain casts psionic shock!", "Missed!"]);
    }

    [Fact]
    public void Pass_BossDropsToZero_PrintsDeadThenOrIsHe()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(6, 4), 20);

        // Act.
        encounter.Attack(OutDirection.East);

        // Assert. 19c8 prints the first half inline and the question on the same line.
        encounter.Messages.ShouldContain("Mondain is dead!...or is he?");
    }

    [Fact]
    public void Move_HealthRunsOut_PrintsThouArtDead()
    {
        // Arrange.
        var encounter = Begin(new(6, 4), new(7, 4), 800, health: 1);

        // Act.
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        encounter.Messages.ShouldBe(["Burned! 1 damage!", "THOU ART DEAD!"]);
    }

    [Fact]
    public void ReadyWeapon_Owned_PrintsTheClassAndTheItemName()
    {
        // Arrange. Weapon 1 is owned.
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x60 + 2, 1);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.ReadyWeapon(1);

        // Assert.
        encounter.Messages[0].ShouldBe("Ready weapon: Dagger");
    }

    [Fact]
    public void CancelReady_PrintsReadyNothing()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.CancelReady();

        // Assert.
        encounter.Messages[0].ShouldBe("Ready nothing");
    }

    [Fact]
    public void PollReadyClass_TimesOutOnThe1500thEmptyPoll()
    {
        // Arrange. 4161 returns 0 after 1,500 polls; StartReadyPrompt restarts the count.
        var encounter = Begin(new(4, 4), new(7, 7), 800);
        encounter.StartReadyPrompt();
        for (int poll = 1; poll < 1500; poll++)
        {
            encounter.PollReadyClass().ShouldBeFalse();
        }

        // Act.
        bool timedOut = encounter.PollReadyClass();
        encounter.StartReadyPrompt();
        bool afterRestart = encounter.PollReadyClass();

        // Assert.
        timedOut.ShouldBeTrue();
        afterRestart.ShouldBeFalse();
    }

    [Fact]
    public void Prompts_ReadTheOpenPromptTextFromTheExecutable()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(3));

        // Act and assert.
        encounter.AttackPrompt.ShouldBe("Attack with bow: ");
        encounter.CastPrompt.ShouldBe("Cast Magic Missile: ");
        encounter.ReadyPromptFor(null).ShouldBe("Ready Weapon,Armour,Spell:");
        encounter.ReadyPromptFor(MondainEquipment.Armour).ShouldBe("Ready armour: ");
    }

    [Fact]
    public void StatusLabelsAndReadyList_ReadTheExecutableText()
    {
        // Arrange. Weapon 1 is owned.
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x60 + 2, 1);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act and assert.
        encounter.HitsLabel.ShouldBe("Hits:");
        encounter.FoodLabel.ShouldBe("Food:");
        encounter.ExperienceLabel.ShouldBe("Exp.:");
        encounter.CoinLabel.ShouldBe("Coin:");
        encounter.ReadyTitle.ShouldBe(" Ready ");
        encounter.ReadyLine(MondainEquipment.Weapon, 1).ShouldBe("b) Dagger");
        encounter.ReadyLine(MondainEquipment.Weapon, 2).ShouldBeNull();
    }

    internal static byte[] Caster(
        int spell,
        int intelligence = 0)
    {
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x2c, spell);
        MondainTests.Word(player, 0x80 + spell * 2, 3);
        MondainTests.Word(player, 0x22, intelligence);
        return player;
    }

    internal static MondainSession Begin(
        MondainPosition player,
        MondainPosition boss,
        int bossHealth,
        byte[]? record = null,
        Func<int, int, int>? roll = null,
        int health = 100,
        bool active = false,
        MondainPosition? wall = null)
    {
        var exe = MondainTests.Fixture(player, boss, bossHealth);
        if (wall is { } blocked)
        {
            MondainTests.Tile(exe, blocked, 1);
        }

        if (active)
        {
            exe.Active = true;
        }

        return MondainTests.Start(exe, record ?? MondainTests.Player(health, 800), roll);
    }
}
