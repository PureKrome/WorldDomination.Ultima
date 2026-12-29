using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

/// <summary>No PLAYER file ever says "inside a tower or dungeon" (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Saving").</summary>
public sealed class DungeonSavingTests
{
    [Theory]
    [InlineData(7, 4, 0x20)]
    [InlineData(9, 5, 0x10)]
    public void EnteringAndLeaving_BothSaveARecordOfTheWorldMap(byte view, byte map, byte ladder)
    {
        // Arrange: E looks at [14] >> 1 (7 tower, 9 dungeon); the view value of a tile is half of it, so the tile is view * 4.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, map, fill: 0);
        var state = fixture.Start();
        state.Map.SetTile(20, 20, (byte)(view * 4));
        state.RefreshView();

        // Act: enter, then take the ladder at (5, 5) out of level 0 (down in a tower, up in a dungeon).
        state.Enter();
        byte inside = state.MapNumber;
        byte savedOnEntry = fixture.Store.Files["PLAYER"][PlayerOffsets.Map];
        DungeonState.Cells(state).SetCell(0, 5, 5, ladder);
        var left = map == 4 ? DungeonLevels.Descend(state) : DungeonLevels.Klimb(state);

        // Assert.
        inside.ShouldBe(map);
        savedOnEntry.ShouldBe((byte)0);
        left.Outcome.ShouldBe(LevelChangeOutcome.Left);
        fixture.Store.Files["PLAYER"][PlayerOffsets.Map].ShouldBe((byte)0);
        fixture.Store.Files["PLAYER"][PlayerOffsets.SavedX].ShouldBe((byte)20);
    }
}
