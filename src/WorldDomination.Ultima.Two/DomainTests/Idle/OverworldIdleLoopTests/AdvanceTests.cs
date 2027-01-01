using static WorldDomination.Ultima.Two.DomainTests.Idle.OverworldIdleLoopTests.OverworldIdleLoopFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Idle.OverworldIdleLoopTests;

/// <summary>The times are worked out by hand: 256 polls of 20 instructions are 10,240 microseconds, and a redraw is 12,071 instructions plus 183 for each drawn cell, 2 microseconds each.</summary>
public sealed class AdvanceTests
{
    [Fact]
    public void Advance_GivenTheFirstPass_ShouldShowTheRotationOfThePromptAndThenRotateAgain()
    {
        // Arrange.
        var (loop, cells, animation, world) = AtSea();
        cells.Redraw(world, animation);
        loop.Start();
        int before = cells.TopRow(0);

        // Act.
        bool early = loop.Advance(Polls - 1, world, new GameSpeed());
        int stillBefore = cells.TopRow(0);
        bool done = loop.Advance(1, world, new GameSpeed());

        // Assert.
        early.ShouldBeFalse();
        done.ShouldBeFalse();
        before.ShouldBe(0);
        stillBefore.ShouldBe(0);
        cells.TopRow(0).ShouldBe(4);
        animation.WaterRow.ShouldBe(8);
        loop.Passes.ShouldBe(1);
    }

    [Fact]
    public void Advance_GivenTheSecondPass_ShouldStartAfterTheRedrawOfTheFirst()
    {
        // Arrange.
        var (loop, cells, animation, world) = AtSea();
        cells.Redraw(world, animation);
        loop.Start();
        loop.Advance(Polls, world, new GameSpeed());

        // Act.
        loop.Advance(SeaRedraw + Polls - 1, world, new GameSpeed());
        int waiting = loop.Passes;
        loop.Advance(1, world, new GameSpeed());

        // Assert.
        waiting.ShouldBe(1);
        loop.Passes.ShouldBe(2);
        cells.TopRow(0).ShouldBe(8);
    }

    [Fact]
    public void Advance_GivenSixtyFourPasses_ShouldBeAnIdlePassAfterTheLastRedraw()
    {
        // Arrange.
        var (loop, cells, animation, world) = OnLand();
        cells.Redraw(world, animation);
        loop.Start();
        const double Whole = 64 * (Polls + DryRedraw);

        // Act.
        bool early = loop.Advance(Whole - 1, world, new GameSpeed());
        bool done = loop.Advance(1, world, new GameSpeed());

        // Assert.
        early.ShouldBeFalse();
        done.ShouldBeTrue();
        loop.Passes.ShouldBe(IdleTiming.PassesPerIdle);
    }

    // 08e7 rebuilds the view, so a cell that changed since the last turn shows, and the next step tests it, after one pass.
    [Fact]
    public void Advance_GivenTheMapChangedSinceTheLastView_ShouldRenewTheViewAndTheNeighbours()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var world = fixture.Start();
        var animation = new TileAnimation();
        var cells = new MapViewCells();
        var loop = new OverworldIdleLoop(cells, animation);
        cells.Redraw(world, animation);
        loop.Start();
        world.X++;

        // Act.
        byte before = world.WestView;
        world.Map.SetTile((byte)(world.X - 1), world.Y, 0);
        loop.Advance(Polls, world, new GameSpeed());

        // Assert.
        before.ShouldNotBe((byte)0);
        world.WestView.ShouldBe((byte)0);
        cells.Value(108).ShouldBe(TileAnimation.WaterView);
    }
}
