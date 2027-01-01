using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainAnimationFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainRefusalFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>The per-poll frames drawn by 1477: hazard, gem glow and boss body.</para>
/// <para>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</para>
/// <para>
/// The refused-command stubs 1194-124e (each a call to refuse, 117e, from the table at CS:20b1) and the move
/// command 0696, row by row: text, sound, gem-lit flag, turn consumption and the cursor.
/// </para>
/// <para>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </para>
/// </summary>
public sealed class RefuseTests
{
    [Fact]
    public void Refuse_GivenAHyperjump_ShouldStartTheGemGlowWithoutWakingMondain()
    {
        // Arrange.
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(4, 4), new(2, 2), 800),
            MondainFixture.Player(100, 800));
        int before = encounter.DisplayTileAt(Gem);

        // Act.
        encounter.Refuse(MondainRefusal.Hyperjump);
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();

        // Assert.
        before.ShouldBe(6);
        encounter.DisplayTileAt(Gem).ShouldBe(7);
        encounter.IsActive.ShouldBeFalse();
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
    public void Refuse_GivenARefusedCommand_ShouldPrintItsRefusal(
        MondainRefusal refusal,
        string expected)
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 7), 800);

        // Act.
        var action = encounter.Refuse(refusal);

        // Assert.
        action.ShouldBe(MondainAction.Refused);
        encounter.Messages[0].ShouldBe(expected);
    }

    [Theory]
    [InlineData(MondainRefusal.Steal, "Steal...he's watching,", "That would be foolish!")]
    [InlineData(MondainRefusal.Transact, "Transact...Mondain will", "not negotiate!")]
    public void Refuse_GivenATwoLineCommand_ShouldPrintBothLines(
        MondainRefusal refusal,
        string first,
        string second)
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Refuse(refusal);

        // Assert.
        encounter.Messages.Take(2).ShouldBe([first, second]);
    }

    [Fact]
    public void Refuse_GivenAHyperjump_ShouldLightTheGemSoApproachingItNoLongerWakesMondain()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(11, 4), new(2, 2), 800);

        // Act.
        encounter.Refuse(MondainRefusal.Hyperjump);
        encounter.Move(OutDirection.East);
        encounter.Move(OutDirection.East);

        // Assert. 0696 sets the active flag only while DS:0190 is zero.
        encounter.GemLit.ShouldBeTrue();
        encounter.IsActive.ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(Refusals), MemberType = typeof(MondainRefusalFixture))]
    public void Refuse_GivenARefusedCommand_ShouldPrintItsLinesAndPlaySoundOneAfterThem(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange.
        var encounter = MondainRefusalFixture.Begin(new(4, 4), new(7, 7), loud: true);

        // Act.
        var action = encounter.Refuse(refusal);

        // Assert.
        action.ShouldBe(MondainAction.Refused);
        encounter.Messages.ShouldBe(lines);
        encounter.TakeSounds().ShouldBe([1]);
    }

    [Theory]
    [MemberData(nameof(Refusals), MemberType = typeof(MondainRefusalFixture))]
    public void Refuse_GivenARefusedCommand_ShouldLeaveTheCursorOnTheEmptyRowBelowTheLines(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange.
        var encounter = MondainRefusalFixture.Begin(new(4, 4), new(7, 7));

        // Act.
        encounter.Refuse(refusal);

        // Assert. 3b46 scrolls and returns the cursor to (1, 24) after each line.
        encounter.Log.ShouldBe([.. Enumerable.Repeat(string.Empty, 3 - lines.Length), .. lines, ""]);
    }

    [Theory]
    [MemberData(nameof(Refusals), MemberType = typeof(MondainRefusalFixture))]
    public void Refuse_GivenARefusedCommand_ShouldStillTakeTheEnemyTurn(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange. 21f9 runs 19c8 and the enemy turn (186f) after every command.
        var encounter = MondainRefusalFixture.Begin(new(4, 4), new(5, 4), active: true);

        // Act.
        encounter.Refuse(refusal);

        // Assert.
        encounter.Messages.ShouldBe([.. lines, "Attacked by Mondain!", "Hit! 23 damage!"]);
    }

    [Theory]
    [MemberData(nameof(Refusals), MemberType = typeof(MondainRefusalFixture))]
    public void Refuse_GivenEachRefusedCommand_ShouldSetTheGemLitFlagOnlyForHyperjump(
        MondainRefusal refusal,
        string[] lines)
    {
        // Arrange.
        var encounter = MondainRefusalFixture.Begin(new(4, 4), new(7, 7));

        // Act.
        encounter.Refuse(refusal);

        // Assert. Only the H stub at 2192 stores DS:0190.
        encounter.GemLit.ShouldBe(refusal == MondainRefusal.Hyperjump);
        lines.ShouldNotBeEmpty();
    }

    [Theory]
    [InlineData(MondainRefusal.Board)]
    [InlineData(MondainRefusal.Steal)]
    [InlineData(MondainRefusal.Xit)]
    public void Refuse_GivenARefusedCommand_ShouldPlaySoundOne(MondainRefusal refusal)
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Refuse(refusal);

        // Assert. Every refusal goes through 117e.
        encounter.TakeSounds().ShouldBe([1]);
    }
}
