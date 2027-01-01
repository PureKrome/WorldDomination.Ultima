namespace WorldDomination.Ultima.Two.DomainTests.TimeDoors.NegateTimeTests;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class RunTests
{
    [Fact]
    public void Run_GivenTheCoinInADungeon_ShouldUseItAndKeepTheCountStillInside()
    {
        // Arrange: item 13 is the strange coin, [e3], record byte 0xad.
        var world = new DungeonWorld();
        world.Record[0xad] = 0x01;

        // Act.
        bool used = NegateTime.Run(world.State).Used;
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        used.ShouldBeTrue();
        world.Record[0xad].ShouldBe((byte)0);
        world.State.NegateTimeTimer.ShouldBe((byte)20);
    }

    [Fact]
    public void Run_GivenNoCoin_ShouldRefuseWithTheEinsteinJoke()
    {
        // Arrange.
        var fixture = new SpaceFixture();

        // Act.
        var (text, used) = NegateTime.Run(fixture.State);

        // Assert.
        used.ShouldBeFalse();
        text.ShouldBe("NEGATE TIME HOW?\rYOU'RE NOT EINSTEIN");
        fixture.State.NegateTimeTimer.ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenACoin_ShouldUseOneUpAndStartTheTwentyTurnTimer()
    {
        // Arrange: BCD 10 coins.
        var fixture = new SpaceFixture();
        fixture.Record[SpaceFixture.StrangeCoin] = 0x10;

        // Act.
        var (text, used) = NegateTime.Run(fixture.State);

        // Assert.
        used.ShouldBeTrue();
        text.ShouldBe("NEGATE TIME\rYOU RUB A COIN...");
        fixture.Record[SpaceFixture.StrangeCoin].ShouldBe((byte)0x09);
        fixture.State.NegateTimeTimer.ShouldBe((byte)20);
    }

    [Fact]
    public void Run_GivenACoin_ShouldStopMonstersAndLeaveTheAttackFree()
    {
        // Arrange: 3c28 writes [26a], the countdown monster movement tests, not the attack block [26c].
        var fixture = new SpaceFixture();
        fixture.Record[SpaceFixture.StrangeCoin] = 0x01;

        // Act.
        NegateTime.Run(fixture.State);

        // Assert.
        fixture.State.NegateTimeTimer.ShouldBe((byte)20);
        fixture.State.AttackBlockTimer.ShouldBe((byte)0);
    }
}
