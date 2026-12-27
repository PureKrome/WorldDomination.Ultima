using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H3 (#304): eras whose dungeon has the same layout share one explored-cell memory; a different layout stays apart.
public sealed partial class GameSessionTests
{
    private const int SharedDungeonKey = (1 * 8) + 5; // Era 1, map 5: the lowest era of the shared dungeon.

    // Era `era` gets a dungeon like AddDungeon's, with an extra wall at cell 0 of level 15 when `different`.
    private void AddDungeonOfEra(byte era, bool different)
    {
        AddDungeon(5);
        var source = MapFileNames.ForLoad(MapFileFamily.Era, 2, 5);
        var names = MapFileNames.ForLoad(MapFileFamily.Era, era, 5);
        byte[] cells = [.. _store.Files[source.Map]];
        if (different)
        {
            cells[(15 * 0x100) + 1] = Wall;
        }

        _store.Files[names.Map] = cells;
    }

    // Starts in the era 2 dungeon with the other eras' files added by the caller and the sidecar seeded before the map is first drawn.
    private GameSession InTheDungeonSeeded(Action<PlayerSidecar> seed)
    {
        var session = StartedWorld(edit: bytes => bytes[Torches] = 1);
        session.World!.Map.SetTile(20, 20, DungeonTile);
        session.World.RefreshView();
        AddDungeon(5);
        AddDungeonOfEra(1, different: false);
        AddDungeonOfEra(3, different: true);
        seed(_sidecarFile!.GetSidecar(session.World.ToPlayerRecord()));
        PressAndAdvance(session, BiosKeys.Character('E'));
        return session;
    }

    [Fact]
    public void Explored_ErasWithTheSameDungeon_ShareTheMemoryOfTheLowestEra()
    {
        // Arrange: era 1 and era 2 hold the same dungeon, era 3 a different one.
        var session = WithSidecar(() => InTheDungeonSeeded(_ => { }));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert: the cell is under era 1's key and not under the era 2 key it was played in.
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.IsMapCellSeen(SharedDungeonKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
        sidecar.IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeFalse();
    }

    [Fact]
    public void Explored_AnOlderSidecarWithOneMemoryForEachEra_IsUnitedAndKept()
    {
        // Arrange: era 1 and era 2 each remember a cell, and era 3 (another dungeon) one too.
        var session = WithSidecar(() => InTheDungeonSeeded(sidecar =>
        {
            sidecar.MarkMapCellSeen(SharedDungeonKey, 3, 1, 1);
            sidecar.MarkMapCellSeen(DungeonMapKey, 3, 2, 2);
            sidecar.MarkEastWallSeen(DungeonMapKey, 4, 6);
            sidecar.MarkDoorKnown(DungeonMapKey, 4, 7, 7);
            sidecar.MarkMapCellSeen((3 * 8) + 5, 3, 3, 3);
        }));
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());

        PressAndAdvance(session, BiosKeys.Character('I'));
        // Assert: the shared key holds both, the old keys are left as they were, and era 3 is not mixed in.
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 1, 1).ShouldBeTrue();
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 2, 2).ShouldBeTrue();
        sidecar.IsEastWallSeen(SharedDungeonKey, 4, 6).ShouldBeTrue();
        sidecar.IsDoorKnown(SharedDungeonKey, 4, 7, 7).ShouldBeTrue();
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 3, 3).ShouldBeFalse();
        sidecar.IsMapCellSeen(DungeonMapKey, 3, 2, 2).ShouldBeTrue();

        // The union is written on the next save, with the old entries still in the file.
        session.SaveExplored();
        var saved = SidecarOnDisk(session)!;
        saved.IsMapCellSeen(SharedDungeonKey, 3, 2, 2).ShouldBeTrue();
        saved.IsMapCellSeen(DungeonMapKey, 3, 2, 2).ShouldBeTrue();
    }

    [Fact]
    public void Explored_ADungeonDifferentFromEveryOtherEra_KeepsItsOwnKey()
    {
        // Arrange: only era 2 has a dungeon file.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert.
        _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
    }
}
