using WorldDomination.Ultima.Two.Domain.FinalFight;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Space;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.FinalFight;

public sealed class MinaxDeathTests
{
    private static SpaceFixture WithEndingMap(byte fill = 0x10)
    {
        var fixture = new SpaceFixture();
        fixture.World.AddMap("MAPX30", fill);
        return fixture;
    }

    [Fact]
    public void Run_StampsRandomCellsThenReloadsTheEndingMap()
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
    public void Run_BeforeTheReload_TheStampedCellsAreTheRubbleTile()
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
    public void TakeText_AfterTheEnding_HasAllThreeParts()
    {
        // Arrange.
        var fixture = WithEndingMap();

        // Act.
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());

        // Assert.
        death.TakeText().ShouldBe(
            "\r\r     MINAX IS DEAD!!\rALL HER WORKS SHALL DIE!\r"
            + "\rYOU FEEL A STRANGE FORCE!"
            + "\r\rYOU HAVE SAVED THE UNIVERSE,\rAND COMPLETED ULTIMA ][! SEEK\rNOW TO CONQUER WICKED EXODUS,\rFOUND IN ULTIMA ]I[-D ]II[-P!");
        death.TakeText().ShouldBeEmpty();
    }

    [Fact]
    public void Run_MapMissing_StopsAfterTheStrangeForce()
    {
        // Arrange.
        var fixture = new SpaceFixture();

        // Act.
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());

        // Assert.
        death.TakeText().ShouldEndWith("\rYOU FEEL A STRANGE FORCE!");
    }

    [Fact]
    public void ScrollStep_MovesYEveryStepAndXEveryFourth()
    {
        // Arrange.
        var fixture = WithEndingMap();
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());
        var positions = new List<(byte X, byte Y)>();

        // Act.
        for (int i = 0; i < 5; i++)
        {
            death.ScrollStep();
            positions.Add((fixture.State.X, fixture.State.Y));
        }

        // Assert: y 1, 2, 3, 4 (x steps), 5.
        positions.ShouldBe([((byte)0, (byte)1), (0, 2), (0, 3), (1, 4), (1, 5)]);
    }

    [Fact]
    public void ScrollStep_WrapsAtSixtyFour()
    {
        // Arrange.
        var fixture = WithEndingMap();
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());
        fixture.State.X = 63;
        fixture.State.Y = 63;

        // Act.
        death.ScrollStep();

        // Assert.
        fixture.State.Y.ShouldBe((byte)0);
        fixture.State.X.ShouldBe((byte)0);
    }

    [Fact]
    public void Run_NeverWritesAFile()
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
