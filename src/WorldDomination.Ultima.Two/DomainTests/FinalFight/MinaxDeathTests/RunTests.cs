using static WorldDomination.Ultima.Two.DomainTests.FinalFight.MinaxDeathTests.MinaxDeathFixture;

namespace WorldDomination.Ultima.Two.DomainTests.FinalFight.MinaxDeathTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenTheEnding_ShouldStampRandomCellsThenReloadTheEndingMap()
    {
        // Arrange: every draw is 0x45, so every stamp lands on (5, 5) after the 0x3f mask.
        var fixture = WithEndingMap();
        var random = new FixedRandom([.. Enumerable.Repeat((byte)0x45, 2 * 64 * 64)]);
        int passes = 0;

        // Act.
        var death = MinaxDeath.Run(fixture.State, random, () => passes++);

        // Assert.
        random.Calls.ShouldBe(2 * 64 * 64);
        passes.ShouldBe(64);
        death.Fault.ShouldBeNull();
        death.Finished.ShouldBeTrue();
        fixture.State.Map.TileAt(5, 5).ShouldBe((byte)0x10);
        fixture.State.X.ShouldBe((byte)0);
        fixture.State.Y.ShouldBe((byte)0);
        fixture.State.AvatarTile.ShouldBe((byte)0x28);
        fixture.State.ViewMode.ShouldBe(OverworldState.WrapViewMode);
    }

    [Fact]
    public void Run_GivenTheTimeBeforeTheReload_ShouldHaveTheStampedCellsAsTheRubbleTile()
    {
        // Arrange: no ending map, so the stamped map stays.
        var fixture = new SpaceFixture();
        var random = new FixedRandom([.. Enumerable.Repeat((byte)0x45, 2 * 64 * 64)]);

        // Act.
        var death = MinaxDeath.Run(fixture.State, random);

        // Assert.
        fixture.State.Map.TileAt(5, 5).ShouldBe(MinaxDeath.RubbleTile);
        death.Fault!.FileName.ShouldBe("MAPX30");
        death.Finished.ShouldBeFalse();
    }

    [Fact]
    public void Run_GivenTheMapIsMissing_ShouldStopAfterTheStrangeForce()
    {
        // Arrange.
        var fixture = new SpaceFixture();

        // Act.
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());

        // Assert.
        death.TakeText().ShouldEndWith("\rYOU FEEL A STRANGE FORCE!");
    }

    [Fact]
    public void Run_GivenTheEnding_ShouldNeverWriteAFile()
    {
        // Arrange.
        var fixture = WithEndingMap();
        var before = fixture.World.Store.Files.ToDictionary(f => f.Key, f => f.Value.ToArray());

        // Act.
        MinaxDeath.Run(fixture.State, new FixedRandom());

        // Assert.
        fixture.World.Store.Files.Keys.ShouldBe(before.Keys, ignoreOrder: true);
        foreach (var file in before)
        {
            fixture.World.Store.Files[file.Key].ShouldBe(file.Value);
        }
    }
}
