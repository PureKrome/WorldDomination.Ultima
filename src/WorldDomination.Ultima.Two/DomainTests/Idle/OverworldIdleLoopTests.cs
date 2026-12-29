using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Idle;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Idle;

/// <summary>
/// The times are worked out by hand: 256 polls of 20 instructions are 10,240 microseconds, and a redraw is 12,071 instructions plus 183 for each drawn cell, 2 microseconds each.
/// </summary>
public sealed class OverworldIdleLoopTests
{
    private const double Polls = 10_240;
    private const double DryRedraw = 24_508;
    private const double SeaRedraw = 97_342;

    // The two screens measured in the recordings (docs/ultima2/exe/ULTIMAII-idle.md): 63 water cells took 60.8 ms a pass and 58 took 59.0 ms, both 3.0 ms more than counted.
    [Theory]
    [InlineData(0, 34_748)]
    [InlineData(58, 55_976)]
    [InlineData(63, 57_806)]
    [InlineData(199, 107_582)]
    public void PassTime_ByWaterCells_IsThePollsAndTheRedraw(int water, double expected)
    {
        // Arrange.
        var speed = new GameSpeed();

        // Act.
        double actual = IdleTiming.PollMicroseconds(speed) + IdleTiming.RedrawMicroseconds(water + 1);

        // Assert.
        actual.ShouldBe(expected);
    }

    // The slowest speed 0x38ff gives word 0 of the delay table 12917 * 6 / 1674 = 46 rounds of 28 instructions.
    [Fact]
    public void PollMicroseconds_AtTheSlowestSpeed_AddsTheDelayToEveryPoll()
    {
        // Arrange.
        var speed = new GameSpeed();
        speed.Reset();
        while (speed.Slower())
        {
        }

        // Act.
        double actual = IdleTiming.PollMicroseconds(speed);

        // Assert.
        actual.ShouldBe(256 * (20 + (28 * 46)) * 2);
    }

    [Fact]
    public void Advance_FirstPass_ShowsTheRotationOfThePromptAndThenRotatesAgain()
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
    public void Advance_SecondPass_StartsAfterTheRedrawOfTheFirst()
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
    public void Advance_SixtyFourPasses_IsAnIdlePassAfterTheLastRedraw()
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

    [Fact]
    public void Start_AfterAnIdlePass_CountsFromTheBeginningAndKeepsTheRotation()
    {
        // Arrange.
        var (loop, cells, animation, world) = OnLand();
        cells.Redraw(world, animation);
        loop.Start();
        loop.Advance(10_000_000, world, new GameSpeed()).ShouldBeTrue();

        // Act.
        loop.Start();
        bool done = loop.Advance(Polls - 1, world, new GameSpeed());

        // Assert: one rotation for each prompt and each pass, 66 in all.
        done.ShouldBeFalse();
        loop.Passes.ShouldBe(0);
        animation.WaterRow.ShouldBe(66 * 4 % 16);
        animation.FieldRow.ShouldBe(66 % 16);
    }

    // 08e7 rebuilds the view, so a cell that changed since the last turn shows, and the next step tests it, after one pass.
    [Fact]
    public void Advance_MapChangedSinceTheLastView_RenewsTheViewAndTheNeighbours()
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

    private static (OverworldIdleLoop Loop, MapViewCells Cells, TileAnimation Animation, OverworldState World) AtSea() => On(0);

    private static (OverworldIdleLoop Loop, MapViewCells Cells, TileAnimation Animation, OverworldState World) OnLand() => On(0x08);

    private static (OverworldIdleLoop Loop, MapViewCells Cells, TileAnimation Animation, OverworldState World) On(byte tile)
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0, tile);
        var animation = new TileAnimation();
        var cells = new MapViewCells();
        return (new OverworldIdleLoop(cells, animation), cells, animation, fixture.Start());
    }
}
