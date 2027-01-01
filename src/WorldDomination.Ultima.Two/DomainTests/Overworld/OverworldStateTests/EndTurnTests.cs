namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class EndTurnTests
{
    [Fact]
    public void EndTurn_GivenTheWorldMap_ShouldCountTimersDownAndKeepTheWrapView()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.Player[PlayerOffsets.GateCountdown] = 200;
        var state = fixture.Start();
        state.MovementBlockTimer = 2;

        // Act.
        var fault = state.EndTurn();

        // Assert.
        fault.ShouldBeNull();
        state.ViewMode.ShouldBe(OverworldState.WrapViewMode);
        state.MovementBlockTimer.ShouldBe((byte)1);
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)199);
    }

    [Fact]
    public void EndTurn_GivenASubMap_ShouldUseViewModeFourAndLeaveTheGateAlone()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, 1);
        var state = fixture.Start();
        state.MapNumber = 1;
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 50;

        // Act.
        state.EndTurn();

        // Assert.
        state.ViewMode.ShouldBe(OverworldState.SubMapViewMode);
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)50);
    }

    [Fact]
    public void EndTurn_GivenARunningTimer_ShouldCountTheTimerDownToZero()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        fixture.Record[SpaceFixture.StrangeCoin] = 0x01;
        NegateTime.Run(fixture.State);

        // Act.
        for (int i = 0; i < 20; i++)
        {
            fixture.State.EndTurn();
        }

        // Assert.
        fixture.State.NegateTimeTimer.ShouldBe((byte)0);
    }
}
