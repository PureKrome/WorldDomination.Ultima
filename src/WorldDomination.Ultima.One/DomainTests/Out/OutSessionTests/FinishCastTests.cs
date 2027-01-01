using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutCastFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>OUT cmd_cast (19ff) outside dungeons: prayer (1769) and the outdoor Magic Missile and Kill (18fc).</summary>
public sealed class FinishCastTests
{
    [Fact]
    public void FinishCast_GivenAnotherKeyAfterThePrompt_ShouldReturnTheChargeAndSpendTheTurn()
    {
        // Arrange.
        var session = Start(Player(3, owned: 2));
        var prompt = session.BeginCast();
        string promptLine = session.CastLine;
        uint before = session.Turns;

        // Act.
        var result = session.FinishCast(null);

        // Assert. 18fc: DS:01e9 "Nothing" and the count goes back up.
        prompt.ShouldBe(OutCastResult.AwaitingDirection);
        promptLine.ShouldBe(OutText.CastWord + "Magic Missile" + OutText.ColonSpace);
        session.IsCasting.ShouldBeFalse();
        result.ShouldBe(OutCastResult.Nothing);
        session.CastLine.ShouldBe(OutText.CastWord + "Magic Missile" + OutText.ColonSpace + OutText.Nothing);
        Owned(session, 3).ShouldBe(2);
        before.ShouldBe(PlayerRecordFixture.Turns);
        session.Turns.ShouldBe(before + 1);
    }
}
