namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainArenaTests;

public sealed class OriginalTests
{
    [Fact]
    public void Original_GivenThePortedDataSegment_ShouldStartTheEncounterAsDosDoes()
    {
        // Arrange and act. DS:0126, 012a, 012e, 0244 and 0246, and the grid at DS:0194.
        var arena = MondainArena.Original();
        var tiles = arena.CopyTiles();

        // Assert.
        arena.Player.ShouldBe(new(3, 4));
        arena.Boss.ShouldBe(new(15, 4));
        arena.BossHealth.ShouldBe((short)1000);
        arena.Form.ShouldBe(MondainForm.Standing);
        arena.Active.ShouldBeFalse();
        tiles.Length.ShouldBe(MondainArena.Width * MondainArena.Height);
        tiles[arena.Player.Index].ShouldBe(MondainArena.PlayerTile);
        tiles[MondainArena.GemPosition.Index].ShouldBe(MondainArena.Gem);
        tiles.Count(tile => tile == MondainArena.Block).ShouldBe(30);
        tiles.All(tile => tile <= MondainArena.PlayerTile).ShouldBeTrue();
        MondainArena.WeaponRange(7).ShouldBe(3);
        MondainArena.WeaponRange(4).ShouldBe(0);
    }
}
