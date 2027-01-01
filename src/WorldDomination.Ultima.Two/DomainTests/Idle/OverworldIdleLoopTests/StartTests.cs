using static WorldDomination.Ultima.Two.DomainTests.Idle.OverworldIdleLoopTests.OverworldIdleLoopFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Idle.OverworldIdleLoopTests;

/// <summary>The times are worked out by hand: 256 polls of 20 instructions are 10,240 microseconds, and a redraw is 12,071 instructions plus 183 for each drawn cell, 2 microseconds each.</summary>
public sealed class StartTests
{
    [Fact]
    public void Start_GivenAnIdlePass_ShouldCountFromTheBeginningAndKeepTheRotation()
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
}
