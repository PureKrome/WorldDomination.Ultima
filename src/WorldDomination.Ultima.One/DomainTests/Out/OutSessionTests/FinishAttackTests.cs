using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

public sealed class FinishAttackTests
{
    [Fact]
    public void FinishAttack_GivenAnAdjacentKill_ShouldDrawCoinsBeforeXpAndLeaveAStaleTail()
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
        OverworldSurvivalFixture.Read(bytes, 0xaa).ShouldBe(1);
        bytes.Slice(FirstObject, ObjectStride).ToArray().ShouldBe(
            record.AsSpan(FirstObject + ObjectStride, ObjectStride).ToArray());
        bytes[FirstObject + ObjectStride + 15].ShouldBe((byte)0xa5);
    }
}
